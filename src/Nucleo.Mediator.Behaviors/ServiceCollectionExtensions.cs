using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Nucleo.Mediator.Behaviors;

/// <summary>Registration of the ready-made behaviors. Behaviors run in registration order.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="LoggingBehavior{TRequest, TResponse}"/> to every request. Requires logging to be
    /// registered (ASP.NET Core and the generic host do it; otherwise call <c>services.AddLogging()</c>).
    /// </summary>
    public static IServiceCollection AddNucleoLoggingBehavior(this IServiceCollection services, Action<LoggingBehaviorOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        var options = new LoggingBehaviorOptions();
        configure?.Invoke(options);
        services.TryAddSingleton(options);
        return services.AddNucleoPipelineBehavior(typeof(LoggingBehavior<,>));
    }

    /// <summary>Adds <see cref="DataAnnotationsValidationBehavior{TRequest, TResponse}"/> to every request.</summary>
    public static IServiceCollection AddNucleoDataAnnotationsValidation(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddNucleoPipelineBehavior(typeof(DataAnnotationsValidationBehavior<,>));
    }
}
