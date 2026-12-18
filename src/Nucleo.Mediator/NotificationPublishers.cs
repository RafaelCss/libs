namespace Nucleo.Mediator;

/// <summary>A notification handler ready to run, as passed to an <see cref="INotificationPublisher"/>.</summary>
/// <param name="Handler">The handler instance (useful for logging or ordering).</param>
/// <param name="Callback">Invokes the handler.</param>
public sealed record NotificationHandlerExecutor(object Handler, Func<INotification, CancellationToken, Task> Callback);

/// <summary>Decides how the handlers of a notification are run. Register one with <see cref="MediatorOptions.UseNotificationPublisher{TPublisher}"/>.</summary>
public interface INotificationPublisher
{
    /// <summary>Runs <paramref name="handlers"/> for <paramref name="notification"/>.</summary>
    Task PublishAsync(IReadOnlyList<NotificationHandlerExecutor> handlers, INotification notification, CancellationToken cancellationToken);
}

/// <summary>
/// Default publisher: runs the handlers one after another, in registration order, and stops at the
/// first exception. Safe with scoped services such as a <c>DbContext</c>.
/// </summary>
public sealed class SequentialNotificationPublisher : INotificationPublisher
{
    /// <inheritdoc />
    public async Task PublishAsync(IReadOnlyList<NotificationHandlerExecutor> handlers, INotification notification, CancellationToken cancellationToken)
    {
        foreach (var handler in handlers)
            await handler.Callback(notification, cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Runs all handlers concurrently and waits for all of them. Every handler runs even if another fails;
/// the returned task faults with the failures. Handlers share the same scope, so do not use this when
/// they touch a non thread-safe scoped service such as a <c>DbContext</c>.
/// </summary>
public sealed class ParallelNotificationPublisher : INotificationPublisher
{
    /// <inheritdoc />
    public Task PublishAsync(IReadOnlyList<NotificationHandlerExecutor> handlers, INotification notification, CancellationToken cancellationToken)
    {
        var tasks = new Task[handlers.Count];
        for (var i = 0; i < tasks.Length; i++)
            tasks[i] = RunAsync(handlers[i], notification, cancellationToken);
        return Task.WhenAll(tasks);

        // async: an exception thrown synchronously by a handler becomes a faulted task instead of
        // preventing the remaining handlers from starting.
        static async Task RunAsync(NotificationHandlerExecutor h, INotification n, CancellationToken ct)
            => await h.Callback(n, ct).ConfigureAwait(false);
    }
}
