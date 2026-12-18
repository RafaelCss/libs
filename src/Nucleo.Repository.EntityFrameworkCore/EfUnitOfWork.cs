using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Nucleo.Repository.EntityFrameworkCore;

/// <summary>Unit of work over a <see cref="DbContext"/> (the same context as the current scope).</summary>
public class EfUnitOfWork<TContext> : IUnitOfWork where TContext : DbContext
{
    private readonly Dictionary<Type, object> _repositories = new();

    /// <summary>The context this unit of work saves.</summary>
    protected TContext Context { get; }

    /// <summary>Creates a unit of work over <paramref name="context"/>.</summary>
    public EfUnitOfWork(TContext context) => Context = context ?? throw new ArgumentNullException(nameof(context));

    /// <inheritdoc />
    public virtual IRepository<T> Repository<T>() where T : class
    {
        if (!_repositories.TryGetValue(typeof(T), out var repository))
        {
            repository = CreateRepository<T>();
            _repositories[typeof(T)] = repository;
        }
        return (IRepository<T>)repository;
    }

    /// <summary>Creates the repository returned by <see cref="Repository{T}"/>. Override to return your own subclass.</summary>
    protected virtual IRepository<T> CreateRepository<T>() where T : class => new EfRepository<TContext, T>(Context);

    /// <inheritdoc />
    public virtual Task<int> CommitAsync(CancellationToken cancellationToken = default)
        => Context.SaveChangesAsync(cancellationToken);

    /// <inheritdoc />
    public virtual async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);

        // Already inside a transaction (nested call): just run; whoever opened it commits.
        if (Context.Database.CurrentTransaction is not null)
        {
            await work(cancellationToken);
            return;
        }

        // The execution strategy honors the provider's automatic retries (e.g. EnableRetryOnFailure).
        var strategy = Context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async ct =>
        {
            await using IDbContextTransaction transaction = await Context.Database.BeginTransactionAsync(ct);
            try
            {
                await work(ct);
                await Context.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                DiscardChanges();
                throw;
            }
        }, cancellationToken);
    }

    /// <inheritdoc />
    public virtual void DiscardChanges()
    {
        foreach (var entry in Context.ChangeTracker.Entries().ToList())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.State = EntityState.Detached;
                    break;
                case EntityState.Modified:
                case EntityState.Deleted:
                    entry.CurrentValues.SetValues(entry.OriginalValues);
                    entry.State = EntityState.Unchanged;
                    break;
            }
        }
    }
}
