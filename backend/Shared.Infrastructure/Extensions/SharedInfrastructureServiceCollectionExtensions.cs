
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.ExceptionHandling;

namespace Shared.Infrastructure.Extensions;

/// <summary>
/// Provides extension methods for registering and configuring shared infrastructure services
/// </summary>
public static class SharedInfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registers the centralized global exception handler in the application's dependency injection container.
    /// Call this method during service registration in Program.cs.
    /// </summary>
    /// <param name="services">The application's service collection.</param>
    /// <returns>The same service collection for method chaining.</returns>
    public static IServiceCollection AddSharedExceptionHandling(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // The handler is stateless and can safely be shared across requests.
        services.AddSingleton<GlobalExceptionHandler>();

        return services;
    }

    /// <summary>
    /// Adds the shared exception handling middleware to the ASP.NET Core HTTP request pipeline.
    /// Call this method early in the application middleware configuration.
    /// </summary>
    /// <param name="app">The application's HTTP request pipeline.</param>
    /// <returns>The application builder for method chaining.</returns>
    public static IApplicationBuilder UseSharedExceptionHandling(
        this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.UseMiddleware<ExceptionHandlingMiddleware>();
    }
}
