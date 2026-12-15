using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Nucleo.Repository.EntityFrameworkCore;

/// <summary>Unidade de trabalho sobre um <see cref="DbContext"/> (o mesmo contexto do escopo da requisição).</summary>
public class EfUnitOfWork<TContext> : IUnitOfWork where TContext : DbContext
{
    private readonly Dictionary<Type, object> _repositories = new();
    protected TContext Context { get; }

    public EfUnitOfWork(TContext context) => Context = context;

    public virtual IRepository<T> Repository<T>() where T : class
    {
        if (!_repositories.TryGetValue(typeof(T), out var repo))
        {
            repo = new EfRepository<TContext, T>(Context);
            _repositories[typeof(T)] = repo;
        }
        return (IRepository<T>)repo;
    }

    public virtual Task<int> CommitAsync(CancellationToken cancellationToken = default)
        => Context.SaveChangesAsync(cancellationToken);

    public virtual async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);

        // Já dentro de uma transação (ex.: chamada aninhada): só executa, quem abriu faz o commit.
        if (Context.Database.CurrentTransaction is not null)
        {
            await work(cancellationToken);
            return;
        }

        // Estratégia de execução: respeita retry automático do provedor (ex.: EnableRetryOnFailure).
        var strategy = Context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async ct =>
        {
            await using IDbContextTransaction tx = await Context.Database.BeginTransactionAsync(ct);
            try
            {
                await work(ct);
                await Context.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch
            {
                await tx.RollbackAsync(CancellationToken.None);
                DiscardChanges();
                throw;
            }
        }, cancellationToken);
    }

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
