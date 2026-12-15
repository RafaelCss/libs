# Nucleo.Mediator

Mediator leve para CQRS: uma requisição, um handler e, se quiser, comportamentos de pipeline
(log, validação, transação). Depende só de `Microsoft.Extensions.DependencyInjection.Abstractions`.

```csharp
public sealed record ObterPedido(Guid Id) : IRequest<PedidoDto?>;

public sealed class ObterPedidoHandler(IRepository<Pedido> pedidos) : IRequestHandler<ObterPedido, PedidoDto?>
{
    public async Task<PedidoDto?> HandleAsync(ObterPedido req, CancellationToken ct = default)
        => (await pedidos.GetByIdAsync(req.Id, ct)) is { } p ? new PedidoDto(p.Id, p.Total) : null;
}

// Program.cs
builder.Services.AddNucleoMediator(typeof(ObterPedido).Assembly);
builder.Services.AddNucleoPipelineBehavior(typeof(LogBehavior<,>)); // opcional

// Controller
var dto = await mediator.SendAsync(new ObterPedido(id), ct);
```

Comandos sem retorno usam `IRequest<Unit>` e devolvem `Unit.Task`.

Pipeline:

```csharp
public sealed class LogBehavior<TReq, TRes>(ILogger<LogBehavior<TReq, TRes>> log) : IPipelineBehavior<TReq, TRes>
    where TReq : IRequest<TRes>
{
    public async Task<TRes> HandleAsync(TReq req, RequestHandlerDelegate<TRes> next, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        try { return await next(); }
        finally { log.LogInformation("{Req} em {Ms} ms", typeof(TReq).Name, sw.ElapsedMilliseconds); }
    }
}
```
