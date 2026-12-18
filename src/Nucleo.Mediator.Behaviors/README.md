# Nucleo.Mediator.Behaviors

Ready-made pipeline behaviors for [Nucleo.Mediator](https://www.nuget.org/packages/Nucleo.Mediator):
request logging with timing, and validation with DataAnnotations.

```
dotnet add package Nucleo.Mediator.Behaviors
```

```csharp
builder.Services
    .AddNucleoMediator(typeof(CreateUser).Assembly)
    .AddNucleoLoggingBehavior()             // first: also logs validation failures
    .AddNucleoDataAnnotationsValidation();
```

Behaviors run in registration order, so register logging first.

## Logging

`LoggingBehavior` logs the request name, how long it took and how it ended. It never logs the request's
contents, which may hold personal data.

| Outcome | Default level |
|---|---|
| Completed | `Debug` |
| Completed, slower than `SlowRequestThreshold` (500 ms) | `Warning` |
| Rejected by validation | `Information` |
| Canceled | `Information` |
| Exception | `Error`, with the exception |

```csharp
.AddNucleoLoggingBehavior(o =>
{
    o.SuccessLevel = LogLevel.Information;
    o.SlowRequestThreshold = TimeSpan.FromSeconds(1); // null disables
});
```

It needs logging to be registered. ASP.NET Core and the generic host do this already; elsewhere, call `services.AddLogging()`.

## DataAnnotations validation

`DataAnnotationsValidationBehavior` validates the request's attributes and `IValidatableObject` before the
handler runs, then throws `RequestValidationException` with every error.

```csharp
public sealed record CreateUser(
    [property: Required, StringLength(100)] string Name,
    [property: EmailAddress] string Email,
    [property: Range(18, 130)] int Age) : IRequest<Guid>;
```

In positional records, use `[property: ...]`. Without it the attribute goes to the constructor parameter
and is not checked. Only the request's own properties are validated, not nested objects.

For complex rules, use [Nucleo.Mediator.FluentValidation](https://www.nuget.org/packages/Nucleo.Mediator.FluentValidation).
Both throw the same exception, so one exception handler covers both. See the
[Nucleo.Mediator README](https://www.nuget.org/packages/Nucleo.Mediator) for an example that returns HTTP 400.
