# Nucleo.Mediator.FluentValidation

[FluentValidation](https://docs.fluentvalidation.net) pipeline behavior for
[Nucleo.Mediator](https://www.nuget.org/packages/Nucleo.Mediator). It runs every `IValidator<TRequest>` of
the request before its handler and throws `RequestValidationException` with all failures.

```
dotnet add package Nucleo.Mediator.FluentValidation
```

```csharp
builder.Services
    .AddNucleoMediator(typeof(CreateOrder).Assembly)
    .AddNucleoFluentValidation(typeof(CreateOrder).Assembly); // registers the validators + the behavior
```

```csharp
public sealed record CreateOrder(Guid CustomerId, IReadOnlyList<OrderLine> Lines) : IRequest<Guid>;

public sealed class CreateOrderValidator : AbstractValidator<CreateOrder>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line => line.RuleFor(l => l.Quantity).GreaterThan(0));
    }
}
```

- Requests without validators pass straight through.
- Validators are registered as scoped, so they can use a `DbContext` or repositories (for example, in `MustAsync`).
- Async rules run with the request's `CancellationToken`.
- `RequestValidationException.Errors` is grouped by property name, in the shape of `ValidationProblemDetails`.

To register the validators yourself, call `AddNucleoFluentValidation()` with no assemblies.
