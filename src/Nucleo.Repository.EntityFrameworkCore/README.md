# Nucleo.Repository.EntityFrameworkCore

Implementação com EF Core dos contratos de `Nucleo.Repository`. Fica na camada **Infrastructure**.

```csharp
builder.Services.AddDbContext<AppDbContext>(o => o.UseMySql(cs, ServerVersion.AutoDetect(cs)));
builder.Services.AddNucleoRepositories<AppDbContext>();
```

Depois injete `IUnitOfWork`, `IRepository<T>` ou `IReadRepository<T>`. No mesmo escopo (requisição
HTTP), todos compartilham o mesmo `DbContext`, então um único `CommitAsync` grava tudo.

Consultas específicas: herde de `EfRepository<AppDbContext, Pedido>` e registre a sua interface.

```csharp
public interface IPedidoRepository : IRepository<Pedido>
{
    Task<IReadOnlyList<Pedido>> EmAbertoAsync(CancellationToken ct);
}

public sealed class PedidoRepository(AppDbContext ctx) : EfRepository<AppDbContext, Pedido>(ctx), IPedidoRepository
{
    public async Task<IReadOnlyList<Pedido>> EmAbertoAsync(CancellationToken ct)
        => await QueryNoTracking().Where(p => p.Status == Status.Aberto).ToListAsync(ct);
}
```

`ExecuteInTransactionAsync` respeita a estratégia de retry do provedor (`EnableRetryOnFailure`).
