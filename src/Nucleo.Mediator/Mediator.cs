using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace Nucleo.Mediator;

/// <summary>
/// Default <see cref="IMediator"/>. Resolves handlers and behaviors from the <see cref="IServiceProvider"/>
/// it was created with (the current scope). The dispatch code for each request and notification type is
/// built once and cached, so there is no reflection per call.
/// </summary>
public sealed class Mediator : IMediator
{
    private static readonly ConcurrentDictionary<Type, object> RequestWrappers = new();
    private static readonly ConcurrentDictionary<Type, NotificationWrapper> NotificationWrappers = new();

    private readonly IServiceProvider _serviceProvider;
    private readonly INotificationPublisher _publisher;

    /// <summary>Creates a mediator over <paramref name="serviceProvider"/>.</summary>
    public Mediator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _publisher = serviceProvider.GetService<INotificationPublisher>() ?? new SequentialNotificationPublisher();
    }

    /// <inheritdoc />
    public Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wrapper = (RequestWrapper<TResponse>)RequestWrappers.GetOrAdd(request.GetType(),
            static t => Activator.CreateInstance(typeof(RequestWrapperImpl<,>).MakeGenericType(t, typeof(TResponse)))!);

        return wrapper.HandleAsync(request, _serviceProvider, cancellationToken);
    }

    /// <inheritdoc />
    public Task PublishAsync(INotification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);

        var wrapper = NotificationWrappers.GetOrAdd(notification.GetType(),
            static t => (NotificationWrapper)Activator.CreateInstance(typeof(NotificationWrapperImpl<>).MakeGenericType(t))!);

        return wrapper.HandleAsync(notification, _serviceProvider, _publisher, cancellationToken);
    }

    private abstract class RequestWrapper<TResponse>
    {
        public abstract Task<TResponse> HandleAsync(IRequest<TResponse> request, IServiceProvider sp, CancellationToken ct);
    }

    private sealed class RequestWrapperImpl<TRequest, TResponse> : RequestWrapper<TResponse>
        where TRequest : IRequest<TResponse>
    {
        public override Task<TResponse> HandleAsync(IRequest<TResponse> request, IServiceProvider sp, CancellationToken ct)
        {
            var typed = (TRequest)request;
            var handler = sp.GetService<IRequestHandler<TRequest, TResponse>>()
                ?? throw new InvalidOperationException(
                    $"No handler registered for {typeof(TRequest).Name}. " +
                    $"Implement IRequestHandler<{typeof(TRequest).Name}, {typeof(TResponse).Name}> " +
                    "and register it with services.AddNucleoMediator(assembly).");

            RequestHandlerDelegate<TResponse> next = () => handler.HandleAsync(typed, ct);

            // Build the pipeline from the inside out: the first registered behavior is the outermost.
            var behaviors = sp.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse();
            foreach (var behavior in behaviors)
            {
                var inner = next;
                next = () => behavior.HandleAsync(typed, inner, ct);
            }

            return next();
        }
    }

    private abstract class NotificationWrapper
    {
        public abstract Task HandleAsync(INotification notification, IServiceProvider sp, INotificationPublisher publisher, CancellationToken ct);
    }

    private sealed class NotificationWrapperImpl<TNotification> : NotificationWrapper
        where TNotification : INotification
    {
        public override Task HandleAsync(INotification notification, IServiceProvider sp, INotificationPublisher publisher, CancellationToken ct)
        {
            var handlers = sp.GetServices<INotificationHandler<TNotification>>()
                .Select(h => new NotificationHandlerExecutor(h, (n, c) => h.HandleAsync((TNotification)n, c)))
                .ToArray();

            return handlers.Length == 0 ? Task.CompletedTask : publisher.PublishAsync(handlers, notification, ct);
        }
    }
}
