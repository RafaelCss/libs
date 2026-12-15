# Nucleo.Repository

Contratos de repositório genérico e unidade de trabalho, sem dependência de ORM.
Referencie este pacote nas camadas **Domain** e **Application**. A implementação fica na
**Infrastructure** (ex.: `Nucleo.Repository.EntityFrameworkCore`).

```csharp
public sealed class CancelarPedidoHandler(IUnitOfWork uow) : IRequestHandler<CancelarPedido, Unit>
{
    public async Task<Unit> HandleAsync(CancelarPedido req, CancellationToken ct = default)
    {
        var pedidos = uow.Repository<Pedido>();
        var pedido = await pedidos.GetByIdAsync(req.Id, ct) ?? throw new KeyNotFoundException();
        pedido.Cancelar();
        await uow.CommitAsync(ct);
        return Unit.Value;
    }
}
```

| Contrato | Para quê |
|---|---|
| `IReadRepository<T>` | Consultas (`GetByIdAsync`, `FindAsync`, `AnyAsync`, `CountAsync`, `QueryNoTracking`). |
| `IRepository<T>` | Consultas + `Add`, `Update`, `Remove` (gravados no commit). |
| `IUnitOfWork` | `Repository<T>()`, `CommitAsync`, `ExecuteInTransactionAsync`, `DiscardChanges`. |
