
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Shared.Infrastructure.ExceptionHandling;

/// <summary>
/// ASP.NET Core middleware that intercepts unhandled exceptions occurring during HTTP request processing.
/// Delegates exception classification and JSON response generation to GlobalExceptionHandler.
/// </summary>
public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    GlobalExceptionHandler handler,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    /// <summary>
    /// Executes the next middleware in the request pipeline and centrally handles any unhandled exceptions.
    /// </summary>
    /// <param name="context">The current HTTP request context.</param>
    /// <returns>A task representing the asynchronous request operation.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            // Continue processing the HTTP request through the pipeline.
            await next(context);
        }
        catch (OperationCanceledException) when (
            context.RequestAborted.IsCancellationRequested)
        {
            // The client disconnected or cancelled the request.
            // There is no point in attempting to send an error response.
            logger.LogDebug(
                "HTTP request was cancelled by the client. TraceId={TraceId}",
                context.TraceIdentifier);
        }
        catch (Exception exception)
        {
            // Delegate exception handling to the centralized handler.
            await handler.HandleAsync(context, exception);
        }
    }
}