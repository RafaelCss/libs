using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Nucleo.Repository.EntityFrameworkCore;

/// <summary>Repositório genérico sobre um <see cref="DbContext"/>. Herde para consultas específicas.</summary>
public class EfRepository<TContext, T> : IRepository<T>
    where TContext : DbContext
    where T : class
{
    protected TContext Context { get; }
    protected DbSet<T> Set { get; }

    public EfRepository(TContext context)
    {
        Context = context;
        Set = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);
        var keys = id as object[] ?? new[] { id };
        return await Set.FindAsync(keys, cancellationToken);
    }

    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().ToListAsync(cancellationToken);

    public virtual async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => await Set.Where(predicate).ToListAsync(cancellationToken);

    public virtual Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(predicate, cancellationToken);

    public virtual Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.AnyAsync(predicate, cancellationToken);

    public virtual Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default)
        => predicate is null ? Set.CountAsync(cancellationToken) : Set.CountAsync(predicate, cancellationToken);

    public virtual IQueryable<T> Query() => Set;
    public virtual IQueryable<T> QueryNoTracking() => Set.AsNoTracking();

    public virtual void Add(T entity) => Set.Add(entity);
    public virtual void AddRange(IEnumerable<T> entities) => Set.AddRange(entities);
    public virtual void Update(T entity) => Set.Update(entity);
    public virtual void Remove(T entity) => Set.Remove(entity);
    public virtual void RemoveRange(IEnumerable<T> entities) => Set.RemoveRange(entities);
}
