using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shared.Contracts.Exceptions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shared.Infrastructure.ExceptionHandling;

/// <summary>
/// Handles unhandled application exceptions centrally and converts them into consistent, structured JSON HTTP responses.
/// This handler also classifies common validation, database, concurrency, authorization and application exceptions.
/// </summary>
public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment)
{
    /// <summary>
    /// Shared JSON serialization settings used for all error responses.
    /// Uses camelCase property names and excludes null properties.
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

    /// <summary>
    /// Converts the supplied exception into an appropriate HTTP response.
    /// Logs the exception and includes a TraceId for troubleshooting.
    /// </summary>
    /// <param name="context">The current HTTP request and response context.</param>
    /// <param name="exception">The exception that occurred during request processing.</param>
    /// <returns>A task representing the asynchronous response-writing operation.</returns>
    public async Task HandleAsync(HttpContext context, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(exception);

        // Once the response has started, its status code and headers cannot safely be changed.
        if (context.Response.HasStarted)
        {
            logger.LogWarning(
                exception,
                "Cannot write an error response because the response has already started. TraceId={TraceId}",
                context.TraceIdentifier);

            return;
        }

        var traceId = context.TraceIdentifier;

        // Determine the appropriate HTTP status and safe error message.
        var (statusCode, title, message, errors) = MapException(exception);

        // Log server-side failures as errors and expected client errors as warnings.
        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "An unhandled exception occurred. TraceId={TraceId}, StatusCode={StatusCode}",
                traceId,
                statusCode);
        }
        else
        {
            logger.LogWarning(
                exception,
                "A request exception was handled. TraceId={TraceId}, StatusCode={StatusCode}",
                traceId,
                statusCode);
        }

        // Keep detailed exception information available only in Development.
        //var details = environment.IsDevelopment()
        //    ? exception.ToString()
        //    : null;

        // Standard response structure shared by all APIs.
        var response = new
        {
            success = false,
            message,
            title,
            status = statusCode,
            traceId,
            errors,
            //details = environment.IsDevelopment() ? exception.ToString() : null
        };

        // Set the HTTP response status and content type.
        // No need to call Response.Clear().
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        // Serialize the response directly into the HTTP response stream.
        // This avoids depending on WriteAsJsonAsync extension methods.
        await JsonSerializer.SerializeAsync(
            context.Response.Body,
            response,
            JsonOptions,
            context.RequestAborted);
    }

    /// <summary>
    /// Identifies the exception type and returns its corresponding
    /// HTTP status code, title, safe message and optional validation errors.
    /// </summary>
    /// <param name="exception">The exception to classify.</param>
    /// <returns>
    /// A tuple containing the HTTP status code, title, message and optional errors.
    /// </returns>
    private static (int StatusCode, string Title, string Message, object? Errors) MapException(Exception exception)
    {
        switch (exception)
        {
            // FluentValidation validation failures.
            case ValidationException validationException:
                var groupedErrors = validationException.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

                return (
                    StatusCodes.Status400BadRequest,
                    "One or more validation errors occurred.",
                    "One or more validation errors occurred.",
                    groupedErrors);

            // Optimistic concurrency conflicts from Entity Framework Core.
            case DbUpdateConcurrencyException:
                return (
                    StatusCodes.Status409Conflict,
                    "Concurrency Conflict",
                    "The record was modified or deleted by another operation. Please refresh and try again.",
                    null);

            // Resource not found.
            case KeyNotFoundException:
                return (
                    StatusCodes.Status404NotFound,
                    "Not Found",
                    "The requested resource could not be found.",
                    null);

            // Authentication failure (401).
            case AuthenticationException:
                return (
                    StatusCodes.Status401Unauthorized,
                    "Unauthorized",
                    exception.Message,
                    null);

            // Authenticated user does not have permission (403).
            case ForbiddenException:
                return (
                    StatusCodes.Status403Forbidden,
                    "Forbidden",
                    exception.Message,
                    null);

            // Business rule violation (422).
            case BusinessRuleException:
                return (
                    StatusCodes.Status422UnprocessableEntity,
                    "Business Rule Violation",
                    exception.Message,
                    null);

            // Resource state conflict (409).
            case ConflictException:
                return (
                    StatusCodes.Status409Conflict,
                    "Conflict",
                    exception.Message,
                    null);

            // Requested resource does not exist (404).
            case NotFoundException:
                return (
                    StatusCodes.Status404NotFound,
                    "Not Found",
                    exception.Message,
                    null);

            // Access is forbidden.
            case UnauthorizedAccessException:
                return (
                    StatusCodes.Status403Forbidden,
                    "Forbidden",
                    "You do not have permission to perform this operation.",
                    null);

            // Invalid arguments supplied to an operation.
            case ArgumentException:
                return (
                    StatusCodes.Status400BadRequest,
                    "Bad Request",
                    "The request contains invalid arguments.",
                    null);

            // SQL Server exceptions, including exceptions wrapped
            // inside DbUpdateException or other exceptions.
            case Exception ex when FindSqlException(ex) is { } sqlException:
                return MapSqlException(sqlException);

            // External HTTP service communication failures.
            case HttpRequestException:
                return (
                    StatusCodes.Status503ServiceUnavailable,
                    "Service Unavailable",
                    "An external service is temporarily unavailable. Please try again later.",
                    null);

            // Explicit operation timeouts.
            case TimeoutException:
                return (
                    StatusCodes.Status503ServiceUnavailable,
                    "Service Unavailable",
                    "The operation timed out. Please try again later.",
                    null);

            // Unexpected exceptions, including InvalidOperationException.
            // Do not expose internal exception messages to API consumers.
            default:
                return (
                    StatusCodes.Status500InternalServerError,
                    "Internal Server Error",
                    "An unexpected error occurred. Please try again later.",
                    null);
        }
    }

    /// <summary>
    /// Converts known SQL Server errors into meaningful HTTP responses.
    /// </summary>
    /// <param name="exception">The SQL Server exception to classify.</param>
    /// <returns>The corresponding HTTP response information.</returns>
    private static (
        int StatusCode,
        string Title,
        string Message,
        object? Errors) MapSqlException(SqlException exception)
    {
        return exception.Number switch
        {
            2601 or 2627 => (StatusCodes.Status409Conflict, "Conflict",
              "A record with the same unique value already exists.", null),
            547 => (StatusCodes.Status409Conflict, "Conflict",
                "The operation cannot be completed because a related record exists or is required.", null),
            1205 => (StatusCodes.Status503ServiceUnavailable, "Service Unavailable",
                "The database operation was interrupted. Please try again.", null),
            -2 => (StatusCodes.Status503ServiceUnavailable, "Service Unavailable",
                "The database operation timed out. Please try again later.", null),
            _ => (StatusCodes.Status500InternalServerError, "Database Error",
                "A database error occurred while processing your request.", null)
        };
    }

    /// <summary>
    /// Searches the complete inner-exception chain for a SQL Server exception.
    /// This handles database exceptions wrapped by Entity Framework Core or other application-level exceptions.
    /// </summary>
    /// <param name="exception">The exception whose inner exceptions are inspected.</param>
    /// <returns>
    /// The first SQL Server exception found; otherwise, null.
    /// </returns>
    private static SqlException? FindSqlException(Exception exception)
    {
        Exception? currentException = exception;

        while (currentException is not null)
        {
            if (currentException is SqlException sqlException)
            {
                return sqlException;
            }

            currentException = currentException.InnerException;
        }

        return null;
    }
}