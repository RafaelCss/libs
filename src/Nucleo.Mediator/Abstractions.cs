namespace Nucleo.Mediator;

/// <summary>A request (command or query) that produces a <typeparamref name="TResponse"/>.</summary>
/// <typeparam name="TResponse">The type returned by the handler.</typeparam>
public interface IRequest<out TResponse> { }

/// <summary>A request that returns no value. Shorthand for <c>IRequest&lt;Unit&gt;</c>.</summary>
public interface IRequest : IRequest<Unit> { }

/// <summary>Empty result for requests that return nothing.</summary>
public readonly record struct Unit
{
    /// <summary>The single value of <see cref="Unit"/>.</summary>
    public static readonly Unit Value = default;

    /// <summary>A completed task holding <see cref="Value"/>.</summary>
    public static Task<Unit> Task { get; } = System.Threading.Tasks.Task.FromResult(Value);
}

/// <summary>Handles a request. There must be exactly one handler per request type.</summary>
public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    /// <summary>Handles <paramref name="request"/> and returns its response.</summary>
    Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Handles a request that returns no value. Implement <see cref="HandleAsync"/> returning a plain
/// <see cref="Task"/>; the mediator sees it as an <c>IRequestHandler&lt;TRequest, Unit&gt;</c>.
/// </summary>
public interface IRequestHandler<in TRequest> : IRequestHandler<TRequest, Unit> where TRequest : IRequest<Unit>
{
    /// <summary>Handles <paramref name="request"/>.</summary>
    new Task HandleAsync(TRequest request, CancellationToken cancellationToken = default);

    async Task<Unit> IRequestHandler<TRequest, Unit>.HandleAsync(TRequest request, CancellationToken cancellationToken)
    {
        await HandleAsync(request, cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

/// <summary>The next step of the pipeline: the next behavior or, at the end, the handler.</summary>
public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();

/// <summary>
/// Wraps the execution of a handler (logging, validation, transactions, metrics...).
/// Behaviors run in the order they were registered: the first one is the outermost.
/// </summary>
public interface IPipelineBehavior<in TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    /// <summary>Runs the behavior. Call <paramref name="next"/> to continue the pipeline.</summary>
    Task<TResponse> HandleAsync(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken);
}

/// <summary>A notification (event) that can have zero or more handlers.</summary>
public interface INotification { }

/// <summary>Handles a notification. Any number of handlers may exist for the same notification type.</summary>
public interface INotificationHandler<in TNotification> where TNotification : INotification
{
    /// <summary>Handles <paramref name="notification"/>.</summary>
    Task HandleAsync(TNotification notification, CancellationToken cancellationToken = default);
}

/// <summary>Sends a request to its single handler.</summary>
public interface ISender
{
    /// <summary>Sends <paramref name="request"/> through the pipeline to its handler.</summary>
    /// <exception cref="InvalidOperationException">No handler is registered for the request type.</exception>
    Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}

/// <summary>Publishes a notification to all of its handlers.</summary>
public interface IPublisher
{
    /// <summary>
    /// Publishes <paramref name="notification"/> to every handler registered for its runtime type.
    /// Does nothing when there are no handlers.
    /// </summary>
    Task PublishAsync(INotification notification, CancellationToken cancellationToken = default);
}

/// <summary>Sends requests and publishes notifications.</summary>
public interface IMediator : ISender, IPublisher { }
