# Nucleo.Repository

Generic repository, unit of work, specification and paging contracts, with no ORM dependency.
Reference it from the **Domain** and **Application** layers. The implementation lives in
**Infrastructure**, for example [Nucleo.Repository.EntityFrameworkCore](https://www.nuget.org/packages/Nucleo.Repository.EntityFrameworkCore).

```
dotnet add package Nucleo.Repository
```

| Contract | Purpose |
|---|---|
| `IReadRepository<T>` | Reads: `GetByIdAsync`, `ExistsAsync`, `FindAsync`, `ListAsync(spec)`, `CountAsync`, `GetPagedAsync`, `QueryNoTracking`... |
| `IRepository<T>` | Reads plus `Add`/`AddAsync`, `Update`, `Remove` (saved on commit) and `DeleteWhereAsync` (immediate). |
| `IUnitOfWork` | `Repository<T>()`, `CommitAsync`, `ExecuteInTransactionAsync`, `DiscardChanges`. |
| `Specification<T>` | Reusable query: filters, includes, ordering, paging, projection. |
| `PagedResult<T>` | A page of items plus `TotalCount`, `TotalPages`, `HasNextPage`... |

## Unit of work

```csharp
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

## Specifications

Build one inline:

```csharp
var spec = Specification.For<Order>()
    .Where(o => o.CustomerId == customerId)
    .Where(o => o.Status == OrderStatus.Open)   // several Where calls are combined with AND
    .Include(o => o.Lines)
    .Include("Lines.Product")                   // nested levels
    .OrderByDescending(o => o.CreatedAt)
    .ThenBy(o => o.Id)
    .AsNoTracking();

var orders = await orders.ListAsync(spec, ct);
```

Or give a query a name by inheriting:

```csharp
public sealed class OpenOrdersOf : Specification<Order>
{
    public OpenOrdersOf(Guid customerId)
        => Where(o => o.CustomerId == customerId && o.Status == OrderStatus.Open)
           .OrderByDescending(o => o.CreatedAt);
}

var count = await orders.CountAsync(new OpenOrdersOf(customerId), ct);
```

Projection loads only the selected columns:

```csharp
var summaries = await orders.ListAsync(
    new OpenOrdersOf(customerId).Select(o => new OrderSummary(o.Id, o.Total)), ct);
```

## Paging

```csharp
PagedResult<OrderSummary> page = await orders.GetPagedAsync(
    Specification.For<Order>().OrderByDescending(o => o.CreatedAt).Select(o => new OrderSummary(o.Id, o.Total)),
    page: 2, pageSize: 20, ct);

// page.Items, page.TotalCount, page.TotalPages, page.HasPreviousPage, page.HasNextPage
var dto = page.Map(s => new OrderSummaryDto(s.Id, s.Total));
```

Always give paged queries an order, or rows may move between pages.

### From a query string: `PageRequest`

`PageRequest.Create` turns untrusted input into a safe page: a page below 1 (or missing) becomes 1, a missing size
becomes 20 and a size above 100 is capped. Both limits can be changed per call.

```csharp
[HttpGet]
public Task<PagedResult<OrderSummary>> List(int? page, int? pageSize, CancellationToken ct) =>
    orders.GetPagedAsync(new RecentOrders(), PageRequest.Create(page, pageSize), ct);

var big = PageRequest.Create(page, pageSize, defaultPageSize: 50, maxPageSize: 500);
```

Lists already in memory (for example fetched from another service) page the same way:

```csharp
PagedResult<NodeDto> page = nodes.ToPagedResult(PageRequest.Create(page, pageSize));
```

`PagedResult<T>` serializes as `{ items, page, pageSize, totalCount, totalPages, hasPreviousPage, hasNextPage }`
(camelCase in ASP.NET Core), so every list endpoint can answer in the same shape.

## Testing

`SpecificationEvaluator.Apply` runs the filters, ordering, paging and projection of a specification on any
`IQueryable`, including in-memory lists:

```csharp
var result = SpecificationEvaluator.Apply(testOrders.AsQueryable(), new OpenOrdersOf(customerId)).ToList();
```
