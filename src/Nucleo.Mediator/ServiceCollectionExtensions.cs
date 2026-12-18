using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Nucleo.Mediator;

/// <summary>Registration of the mediator in an <see cref="IServiceCollection"/>.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IMediator"/>, <see cref="ISender"/> and <see cref="IPublisher"/> (scoped) and every
    /// concrete request and notification handler found in <paramref name="assemblies"/>.
    /// </summary>
    /// <example><code>services.AddNucleoMediator(typeof(CreateOrder).Assembly);</code></example>
    public static IServiceCollection AddNucleoMediator(this IServiceCollection services, params Assembly[] assemblies)
        => services.AddNucleoMediator(o => o.RegisterServicesFromAssemblies(assemblies));

    /// <summary>Registers the mediator with the given options.</summary>
    /// <example>
    /// <code>
    /// services.AddNucleoMediator(o => o
    ///     .RegisterServicesFromAssemblyContaining&lt;CreateOrder&gt;()
    ///     .AddBehavior(typeof(LoggingBehavior&lt;,&gt;)));
    /// </code>
    /// </example>
    public static IServiceCollection AddNucleoMediator(this IServiceCollection services, Action<MediatorOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        var options = new MediatorOptions();
        configure(options);

        services.TryAddScoped<Mediator>();
        services.TryAddScoped<IMediator>(sp => sp.GetRequiredService<Mediator>());
        services.TryAddScoped<ISender>(sp => sp.GetRequiredService<Mediator>());
        services.TryAddScoped<IPublisher>(sp => sp.GetRequiredService<Mediator>());
        services.TryAdd(ServiceDescriptor.Singleton(typeof(INotificationPublisher), options.NotificationPublisherType));

        foreach (var type in options.Assemblies.SelectMany(LoadableTypes))
        {
            if (type is not { IsClass: true, IsAbstract: false } || type.IsGenericTypeDefinition) continue;

            foreach (var itf in type.GetInterfaces().Where(i => i.IsGenericType))
            {
                var definition = itf.GetGenericTypeDefinition();
                if (definition == typeof(IRequestHandler<,>))
                    AddRequestHandler(services, itf, type, options.HandlerLifetime);
                else if (definition == typeof(INotificationHandler<>))
                    services.TryAddEnumerable(new ServiceDescriptor(itf, type, options.HandlerLifetime));
            }
        }

        foreach (var behavior in options.BehaviorTypes)
            services.AddNucleoPipelineBehavior(behavior);

        return services;
    }

    /// <summary>
    /// Adds a pipeline behavior (scoped). Pass an open generic type, such as <c>typeof(LoggingBehavior&lt;,&gt;)</c>,
    /// to apply it to every request, or a closed type to apply it only to the requests it implements.
    /// Behaviors run in registration order; adding the same type twice has no effect.
    /// </summary>
    public static IServiceCollection AddNucleoPipelineBehavior(this IServiceCollection services, Type behaviorType)
    {
        ArgumentNullException.ThrowIfNull(services);
        EnsureBehaviorType(behaviorType);

        var serviceTypes = behaviorType.IsGenericTypeDefinition
            ? [typeof(IPipelineBehavior<,>)]
            : behaviorType.GetInterfaces().Where(IsPipelineBehavior).ToArray();

        foreach (var serviceType in serviceTypes)
        {
            if (services.Any(d => d.ServiceType == serviceType && d.ImplementationType == behaviorType)) continue;
            services.AddScoped(serviceType, behaviorType);
        }
        return services;
    }

    internal static void EnsureBehaviorType(Type behaviorType)
    {
        ArgumentNullException.ThrowIfNull(behaviorType);
        if (behaviorType is not { IsClass: true, IsAbstract: false } || !behaviorType.GetInterfaces().Any(IsPipelineBehavior))
            throw new ArgumentException(
                $"{behaviorType.Name} must be a concrete class that implements IPipelineBehavior<TRequest, TResponse>.",
                nameof(behaviorType));
    }

    private static bool IsPipelineBehavior(Type itf)
        => itf.IsGenericType && itf.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>);

    private static void AddRequestHandler(IServiceCollection services, Type serviceType, Type implementationType, ServiceLifetime lifetime)
    {
        var existing = services.FirstOrDefault(d => d.ServiceType == serviceType);
        if (existing is null)
        {
            services.Add(new ServiceDescriptor(serviceType, implementationType, lifetime));
            return;
        }
        if (existing.ImplementationType == implementationType) return;

        throw new InvalidOperationException(
            $"More than one handler for {serviceType.GenericTypeArguments[0].Name}: " +
            $"{implementationType.FullName} and {existing.ImplementationType?.FullName ?? "a handler registered earlier"}. " +
            "A request must have exactly one handler.");
    }

    private static IEnumerable<Type> LoadableTypes(Assembly assembly)
    {
        try { return assembly.GetTypes(); }
        catch (ReflectionTypeLoadException ex) { return ex.Types.Where(t => t is not null)!; }
    }
}
