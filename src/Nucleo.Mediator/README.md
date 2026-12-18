# Nucleo.Mediator

Lightweight mediator for CQRS in .NET 8 and .NET 10: requests with a single handler, notifications with
any number of handlers, and pipeline behaviors. Its only dependency is
`Microsoft.Extensions.DependencyInjection.Abstractions`.

```
dotnet add package Nucleo.Mediator
```

## Register

```csharp
builder.Services.AddNucleoMediator(typeof(GetOrder).Assembly);
```

This scans the assembly for request and notification handlers and registers `IMediator`, `ISender` and
`IPublisher` (scoped). For more control:

```csharp
builder.Services.AddNucleoMediator(o => o
    .RegisterServicesFromAssemblyContaining<GetOrder>()
    .AddBehavior(typeof(TimingBehavior<,>))   // open generic: every request
    .AddBehavior<AuditCreateOrder>()          // closed: only the requests it implements
    .UseParallelNotifications());             // default: sequential
```

## Requests

A request has exactly one handler.

```csharp
public sealed record GetOrder(Guid Id) : IRequest<OrderDto?>;

public sealed class GetOrderHandler(AppDbContext db) : IRequestHandler<GetOrder, OrderDto?>
{
    public async Task<OrderDto?> HandleAsync(GetOrder request, CancellationToken ct = default)
        => await db.Orders.Where(o => o.Id == request.Id)
                          .Select(o => new OrderDto(o.Id, o.Total))
                          .FirstOrDefaultAsync(ct);
}

// In a controller or endpoint
app.MapGet("/orders/{id}", async (Guid id, ISender sender, CancellationToken ct)
    => await sender.SendAsync(new GetOrder(id), ct) is { } order ? Results.Ok(order) : Results.NotFound());
```

Requests that return nothing implement `IRequest`, and their handlers implement `IRequestHandler<TRequest>`
and return a plain `Task`:

```csharp
public sealed record CancelOrder(Guid Id) : IRequest;

public sealed class CancelOrderHandler(IUnitOfWork uow) : IRequestHandler<CancelOrder>
{
    public async Task HandleAsync(CancelOrder request, CancellationToken ct = default)
    {
        var order = await uow.Repository<Order>().GetByIdAsync(request.Id, ct) ?? throw new KeyNotFoundException();
        order.Cancel();
        await uow.CommitAsync(ct);
    }
}
```

## Notifications

A notification can have zero or more handlers. `PublishAsync` dispatches on the notification's runtime type,
so a list of `INotification` (such as domain events) works.

```csharp
public sealed record OrderPlaced(Guid OrderId) : INotification;

public sealed class SendConfirmationEmail(IEmailSender email) : INotificationHandler<OrderPlaced>
{
    public Task HandleAsync(OrderPlaced n, CancellationToken ct = default) => email.SendOrderConfirmationAsync(n.OrderId, ct);
}

await publisher.PublishAsync(new OrderPlaced(order.Id), ct);
```

| Publisher | Behavior |
|---|---|
| `SequentialNotificationPublisher` (default) | One handler after another, in registration order. Stops at the first exception. |
| `ParallelNotificationPublisher` | All handlers at once; every handler runs even if one fails. Do not use when handlers share a `DbContext`. |
| Your own `INotificationPublisher` | `o.UseNotificationPublisher<MyPublisher>()`. |

## Pipeline behaviors

Behaviors wrap the handler, in registration order (the first one is the outermost).

```csharp
public sealed class TimingBehavior<TRequest, TResponse>(ILogger<TimingBehavior<TRequest, TResponse>> log)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> HandleAsync(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var start = Stopwatch.GetTimestamp();
        try { return await next(); }
        finally { log.LogInformation("{Request} took {Ms} ms", typeof(TRequest).Name, Stopwatch.GetElapsedTime(start).TotalMilliseconds); }
    }
}
```

Ready-made behaviors:

- [Nucleo.Mediator.Behaviors](https://www.nuget.org/packages/Nucleo.Mediator.Behaviors): logging and DataAnnotations validation.
- [Nucleo.Mediator.FluentValidation](https://www.nuget.org/packages/Nucleo.Mediator.FluentValidation): FluentValidation.

Both throw `RequestValidationException`, whose `Errors` has the shape of ASP.NET Core's
`ValidationProblemDetails`:

```csharp
app.UseExceptionHandler(e => e.Run(async ctx =>
{
    if (ctx.Features.Get<IExceptionHandlerFeature>()?.Error is RequestValidationException ex)
        await Results.ValidationProblem(ex.Errors.ToDictionary()).ExecuteAsync(ctx);
}));
```

## Notes

- Handlers are scoped by default (`o.HandlerLifetime` changes it).
- Calling `AddNucleoMediator` twice with the same assembly is harmless; two handlers for the same request throw at startup.
- Dispatch code is built once per request type and cached; there is no reflection per call.
