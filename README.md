<p align="center"><img src="assets/icon.png" width="96" alt="Nucleo"></p>

# Nucleo

[![CI](https://github.com/RafaelCss/libs/actions/workflows/publish.yml/badge.svg)](https://github.com/RafaelCss/libs/actions/workflows/publish.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Small, focused building blocks for .NET applications that follow CQRS and Clean Architecture: a mediator
with pipeline behaviors and notifications, and a repository/unit-of-work layer with specifications and
paging. Each package has few dependencies and targets .NET 8 and .NET 10.

| Package | Version | Layer | What it has |
|---|---|---|---|
| [Nucleo.Mediator](src/Nucleo.Mediator) | [![NuGet](https://img.shields.io/nuget/v/Nucleo.Mediator.svg)](https://www.nuget.org/packages/Nucleo.Mediator) | Application | `IRequest`, `INotification`, handlers, `IPipelineBehavior`, `IMediator` |
| [Nucleo.Mediator.Behaviors](src/Nucleo.Mediator.Behaviors) | [![NuGet](https://img.shields.io/nuget/v/Nucleo.Mediator.Behaviors.svg)](https://www.nuget.org/packages/Nucleo.Mediator.Behaviors) | Application | Logging and DataAnnotations validation behaviors |
| [Nucleo.Mediator.FluentValidation](src/Nucleo.Mediator.FluentValidation) | [![NuGet](https://img.shields.io/nuget/v/Nucleo.Mediator.FluentValidation.svg)](https://www.nuget.org/packages/Nucleo.Mediator.FluentValidation) | Application | FluentValidation behavior |
| [Nucleo.Repository](src/Nucleo.Repository) | [![NuGet](https://img.shields.io/nuget/v/Nucleo.Repository.svg)](https://www.nuget.org/packages/Nucleo.Repository) | Domain / Application | `IRepository<T>`, `IUnitOfWork`, `Specification<T>`, `PagedResult<T>` (no ORM) |
| [Nucleo.Repository.EntityFrameworkCore](src/Nucleo.Repository.EntityFrameworkCore) | [![NuGet](https://img.shields.io/nuget/v/Nucleo.Repository.EntityFrameworkCore.svg)](https://www.nuget.org/packages/Nucleo.Repository.EntityFrameworkCore) | Infrastructure | EF Core implementation with transactions |

## Quick start

```
dotnet add package Nucleo.Mediator
dotnet add package Nucleo.Mediator.FluentValidation
dotnet add package Nucleo.Repository.EntityFrameworkCore
```

```csharp
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connectionString));
builder.Services.AddNucleoRepositories<AppDbContext>();
builder.Services
    .AddNucleoMediator(typeof(CreateOrder).Assembly)
    .AddNucleoFluentValidation(typeof(CreateOrder).Assembly);
```

```csharp
public sealed record CreateOrder(Guid CustomerId, decimal Total) : IRequest<Guid>;

public sealed class CreateOrderHandler(IUnitOfWork uow, IPublisher publisher) : IRequestHandler<CreateOrder, Guid>
{
    public async Task<Guid> HandleAsync(CreateOrder request, CancellationToken ct = default)
    {
        var order = new Order(request.CustomerId, request.Total);
        await uow.Repository<Order>().AddAsync(order, ct);
        await uow.CommitAsync(ct);
        await publisher.PublishAsync(new OrderPlaced(order.Id), ct);
        return order.Id;
    }
}

app.MapPost("/orders", async (CreateOrder command, ISender sender, CancellationToken ct)
    => Results.Ok(await sender.SendAsync(command, ct)));
```

Each package's README covers it in full.

## Design

- **Contracts apart from implementations.** `Nucleo.Repository` has no ORM dependency, so the domain does
  not depend on infrastructure.
- **No reflection per call.** The mediator builds dispatch code once per request type.
- **One exception for validation.** Every validation behavior throws `RequestValidationException`, whose
  errors map directly to `ValidationProblemDetails`.

## Building

```powershell
dotnet test Nucleo.Libs.slnx
./pack.ps1                 # tests and packs into ./nupkgs
```

Releases are published by GitHub Actions when a `v*` tag is pushed. See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

[MIT](LICENSE)
