# Nucleo.Repository.EntityFrameworkCore

Entity Framework Core implementation of [Nucleo.Repository](https://www.nuget.org/packages/Nucleo.Repository):
generic repository, unit of work with transactions, specifications and paging. It belongs in the
**Infrastructure** layer and works with any relational EF Core 9+ provider (SQL Server, PostgreSQL, MySQL,
SQLite...).

```
dotnet add package Nucleo.Repository.EntityFrameworkCore
```

```csharp
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connectionString));
builder.Services.AddNucleoRepositories<AppDbContext>();
```

Then inject `IUnitOfWork`, `IRepository<T>` or `IReadRepository<T>`. Within one scope (an HTTP request), they
all share the same `DbContext`, so a single `CommitAsync` saves everything.

## Transactions

```csharp
await uow.ExecuteInTransactionAsync(async ct =>
{
    await uow.Repository<Order>().AddAsync(order, ct);
    await uow.CommitAsync(ct);                                   // gets the generated id
    await uow.Repository<Payment>().AddAsync(new Payment(order.Id), ct);
}, ct);                                                          // saves and commits at the end
```

- On error, the transaction is rolled back and pending changes are discarded.
- It respects the provider's retry strategy (`EnableRetryOnFailure`); the whole block is retried.
- Nested calls join the outer transaction.

## Bulk delete

```csharp
var deleted = await logs.DeleteWhereAsync(l => l.CreatedAt < cutoff, ct); // one DELETE, runs immediately
```

For bulk updates, use EF Core directly: `repository.Query().Where(...).ExecuteUpdateAsync(...)`.

## Paging any query

`ToPagedResultAsync` pages any `IQueryable`, with or without the repository: one `COUNT` and one query with
`OFFSET`/`LIMIT`. Order the query first.

```csharp
var page = await db.Orders
    .Where(o => o.CustomerId == customerId)
    .OrderByDescending(o => o.CreatedAt).ThenBy(o => o.Id)
    .Select(o => new OrderDto(o.Id, o.Total))
    .ToPagedResultAsync(PageRequest.Create(page, pageSize), ct);
```

## Custom repositories

Inherit from `EfRepository` for queries that do not fit a specification:

```csharp
public interface IOrderRepository : IRepository<Order>
{
    Task<decimal> RevenueAsync(DateOnly day, CancellationToken ct);
}

public sealed class OrderRepository(AppDbContext db) : EfRepository<AppDbContext, Order>(db), IOrderRepository
{
    public Task<decimal> RevenueAsync(DateOnly day, CancellationToken ct)
        => QueryNoTracking().Where(o => DateOnly.FromDateTime(o.CreatedAt) == day).SumAsync(o => o.Total, ct);
}

builder.Services.AddScoped<IOrderRepository, OrderRepository>();
```

To make `uow.Repository<Order>()` return your class too, inherit from `EfUnitOfWork<AppDbContext>`, override
`CreateRepository<T>()`, and register your unit of work before `AddNucleoRepositories`.

## Specifications

`EfSpecificationEvaluator.Apply` turns a specification into an EF Core query (includes, `AsNoTracking`,
`AsSplitQuery`, filters, ordering, paging, projection), so you can use one outside the repository too:

```csharp
var query = EfSpecificationEvaluator.Apply(db.Orders, new OpenOrdersOf(customerId));
```
