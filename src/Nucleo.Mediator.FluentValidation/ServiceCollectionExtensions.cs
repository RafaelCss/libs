using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Nucleo.Mediator.FluentValidation;

/// <summary>Registration of <see cref="FluentValidationBehavior{TRequest, TResponse}"/>.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers every <see cref="IValidator{T}"/> in <paramref name="assemblies"/> (scoped) and adds
    /// <see cref="FluentValidationBehavior{TRequest, TResponse}"/> to every request. With no assemblies,
    /// only the behavior is added (register the validators yourself).
    /// </summary>
    /// <example><code>services.AddNucleoFluentValidation(typeof(CreateOrderValidator).Assembly);</code></example>
    public static IServiceCollection AddNucleoFluentValidation(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);

        if (assemblies.Length > 0)
            services.AddValidatorsFromAssemblies(assemblies);

        return services.AddNucleoPipelineBehavior(typeof(FluentValidationBehavior<,>));
    }
}
