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

## Installation

The packages are on [nuget.org](https://www.nuget.org/packages?q=Nucleo.), the default NuGet source, so they
need no extra configuration or token. Install only the ones each project needs.

**.NET CLI**

```
dotnet add package Nucleo.Mediator
dotnet add package Nucleo.Mediator.Behaviors
dotnet add package Nucleo.Mediator.FluentValidation
dotnet add package Nucleo.Repository
dotnet add package Nucleo.Repository.EntityFrameworkCore
```

**PackageReference** (`.csproj`)

```xml
<ItemGroup>
  <PackageReference Include="Nucleo.Mediator" Version="2.*" />
  <PackageReference Include="Nucleo.Repository.EntityFrameworkCore" Version="2.*" />
</ItemGroup>
```

**Visual Studio**: *Manage NuGet Packages → Browse*, search for `Nucleo.`.

In a Clean Architecture solution, each layer references only what it uses:

| Project | Packages |
|---|---|
| `MyApp.Domain` | `Nucleo.Repository` |
| `MyApp.Application` | `Nucleo.Mediator`, `Nucleo.Repository`, and optionally `Nucleo.Mediator.Behaviors` or `Nucleo.Mediator.FluentValidation` |
| `MyApp.Infrastructure` | `Nucleo.Repository.EntityFrameworkCore` |
| `MyApp.Api` | nothing extra (it gets them through the references above) |

Requirements: .NET 8 or later. `Nucleo.Repository.EntityFrameworkCore` needs EF Core 9 or later and a
relational provider.

## Quick start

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

Releases are automated: Conventional Commits on `main` feed a release pull request, and merging it publishes
to nuget.org. See [CONTRIBUTING.md](CONTRIBUTING.md) and [CHANGELOG.md](CHANGELOG.md).

## License

[MIT](LICENSE)
