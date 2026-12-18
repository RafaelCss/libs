using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Nucleo.Mediator;

/// <summary>Configuration for <see cref="ServiceCollectionExtensions.AddNucleoMediator(IServiceCollection, Action{MediatorOptions})"/>.</summary>
public sealed class MediatorOptions
{
    internal List<Assembly> Assemblies { get; } = [];
    internal List<Type> BehaviorTypes { get; } = [];

    /// <summary>Lifetime of the request and notification handlers found by scanning. Default: <see cref="ServiceLifetime.Scoped"/>.</summary>
    public ServiceLifetime HandlerLifetime { get; set; } = ServiceLifetime.Scoped;

    /// <summary>The <see cref="INotificationPublisher"/> used by <see cref="IPublisher.PublishAsync"/>. Default: <see cref="SequentialNotificationPublisher"/>.</summary>
    public Type NotificationPublisherType { get; private set; } = typeof(SequentialNotificationPublisher);

    /// <summary>Registers every request and notification handler in <paramref name="assembly"/>.</summary>
    public MediatorOptions RegisterServicesFromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        if (!Assemblies.Contains(assembly)) Assemblies.Add(assembly);
        return this;
    }

    /// <summary>Registers every request and notification handler in <paramref name="assemblies"/>.</summary>
    public MediatorOptions RegisterServicesFromAssemblies(params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        foreach (var assembly in assemblies) RegisterServicesFromAssembly(assembly);
        return this;
    }

    /// <summary>Registers every request and notification handler in the assembly that contains <typeparamref name="T"/>.</summary>
    public MediatorOptions RegisterServicesFromAssemblyContaining<T>() => RegisterServicesFromAssembly(typeof(T).Assembly);

    /// <summary>
    /// Adds a pipeline behavior. Pass an open generic type, such as <c>typeof(LoggingBehavior&lt;,&gt;)</c>, to
    /// apply it to every request, or a closed type to apply it to the requests it implements.
    /// Behaviors run in the order they are added.
    /// </summary>
    public MediatorOptions AddBehavior(Type behaviorType)
    {
        ServiceCollectionExtensions.EnsureBehaviorType(behaviorType);
        BehaviorTypes.Add(behaviorType);
        return this;
    }

    /// <summary>Adds a closed pipeline behavior. See <see cref="AddBehavior(Type)"/>.</summary>
    public MediatorOptions AddBehavior<TBehavior>() where TBehavior : class => AddBehavior(typeof(TBehavior));

    /// <summary>Uses <typeparamref name="TPublisher"/> to run notification handlers.</summary>
    public MediatorOptions UseNotificationPublisher<TPublisher>() where TPublisher : class, INotificationPublisher
    {
        NotificationPublisherType = typeof(TPublisher);
        return this;
    }

    /// <summary>Runs notification handlers concurrently. See <see cref="ParallelNotificationPublisher"/> before using it.</summary>
    public MediatorOptions UseParallelNotifications() => UseNotificationPublisher<ParallelNotificationPublisher>();
}
