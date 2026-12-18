using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Nucleo.Repository.EntityFrameworkCore;

/// <summary>Generic repository over a <see cref="DbContext"/>. Inherit from it to add specific queries.</summary>
public class EfRepository<TContext, T> : IRepository<T>
    where TContext : DbContext
    where T : class
{
    /// <summary>The context this repository works on.</summary>
    protected TContext Context { get; }

    /// <summary>The set of <typeparamref name="T"/>.</summary>
    protected DbSet<T> Set { get; }

    /// <summary>Creates a repository over <paramref name="context"/>.</summary>
    public EfRepository(TContext context)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
        Set = context.Set<T>();
    }

    /// <inheritdoc />
    public virtual async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
        => await Set.FindAsync(KeyValues(id), cancellationToken);

    /// <inheritdoc />
    public virtual Task<bool> ExistsAsync(object id, CancellationToken cancellationToken = default)
        => Set.AnyAsync(KeyPredicate(KeyValues(id)), cancellationToken);

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => await Set.Where(predicate).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(predicate, cancellationToken);

    /// <inheritdoc />
    public virtual Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.AnyAsync(predicate, cancellationToken);

    /// <inheritdoc />
    public virtual Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default)
        => predicate is null ? Set.CountAsync(cancellationToken) : Set.CountAsync(predicate, cancellationToken);

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<T>> ListAsync(ISpecification<T> specification, CancellationToken cancellationToken = default)
        => await EfSpecificationEvaluator.Apply(Set, specification).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<TResult>> ListAsync<TResult>(ISpecification<T, TResult> specification, CancellationToken cancellationToken = default)
        => await EfSpecificationEvaluator.Apply(Set, specification).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<T?> FirstOrDefaultAsync(ISpecification<T> specification, CancellationToken cancellationToken = default)
        => EfSpecificationEvaluator.Apply(Set, specification).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<TResult?> FirstOrDefaultAsync<TResult>(ISpecification<T, TResult> specification, CancellationToken cancellationToken = default)
        => EfSpecificationEvaluator.Apply(Set, specification).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<bool> AnyAsync(ISpecification<T> specification, CancellationToken cancellationToken = default)
        => SpecificationEvaluator.ApplyCriteria(Set, specification).AnyAsync(cancellationToken);

    /// <inheritdoc />
    public virtual Task<int> CountAsync(ISpecification<T> specification, CancellationToken cancellationToken = default)
        => SpecificationEvaluator.ApplyCriteria(Set, specification).CountAsync(cancellationToken);

    /// <inheritdoc />
    public virtual async Task<PagedResult<T>> GetPagedAsync(ISpecification<T> specification, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        EnsurePage(page, pageSize);
        var total = await CountAsync(specification, cancellationToken);
        var items = total == 0
            ? []
            : await EfSpecificationEvaluator.Apply(Set, specification, applyPaging: false)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync(cancellationToken);
        return new PagedResult<T>(items, page, pageSize, total);
    }

    /// <inheritdoc />
    public virtual async Task<PagedResult<TResult>> GetPagedAsync<TResult>(ISpecification<T, TResult> specification, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        EnsurePage(page, pageSize);
        var total = await CountAsync(specification, cancellationToken);
        var items = total == 0
            ? []
            : await EfSpecificationEvaluator.Apply(Set, specification, applyPaging: false)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync(cancellationToken);
        return new PagedResult<TResult>(items, page, pageSize, total);
    }

    /// <inheritdoc />
    public virtual IQueryable<T> Query() => Set;

    /// <inheritdoc />
    public virtual IQueryable<T> QueryNoTracking() => Set.AsNoTracking();

    /// <inheritdoc />
    public virtual void Add(T entity) => Set.Add(entity);

    /// <inheritdoc />
    public virtual async Task AddAsync(T entity, CancellationToken cancellationToken = default)
        => await Set.AddAsync(entity, cancellationToken);

    /// <inheritdoc />
    public virtual void AddRange(IEnumerable<T> entities) => Set.AddRange(entities);

    /// <inheritdoc />
    public virtual Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        => Set.AddRangeAsync(entities, cancellationToken);

    /// <inheritdoc />
    public virtual void Update(T entity) => Set.Update(entity);

    /// <inheritdoc />
    public virtual void UpdateRange(IEnumerable<T> entities) => Set.UpdateRange(entities);

    /// <inheritdoc />
    public virtual void Remove(T entity) => Set.Remove(entity);

    /// <inheritdoc />
    public virtual void RemoveRange(IEnumerable<T> entities) => Set.RemoveRange(entities);

    /// <inheritdoc />
    public virtual Task<int> DeleteWhereAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return Set.Where(predicate).ExecuteDeleteAsync(cancellationToken);
    }

    private static object?[] KeyValues(object id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return id as object?[] ?? [id];
    }

    /// <summary>Builds <c>e =&gt; EF.Property(e, "Key1") == v1 &amp;&amp; ...</c> for the primary key, with parameterized values.</summary>
    private Expression<Func<T, bool>> KeyPredicate(object?[] values)
    {
        var key = Context.Model.FindEntityType(typeof(T))?.FindPrimaryKey()
            ?? throw new InvalidOperationException($"{typeof(T).Name} has no primary key in {typeof(TContext).Name}.");
        if (values.Length != key.Properties.Count)
            throw new ArgumentException(
                $"{typeof(T).Name} has a key with {key.Properties.Count} part(s), but {values.Length} value(s) were given.", nameof(values));

        var entity = Expression.Parameter(typeof(T), "e");
        Expression? body = null;
        for (var i = 0; i < values.Length; i++)
        {
            var property = key.Properties[i];
            var column = Expression.Call(typeof(EF), nameof(EF.Property), [property.ClrType], entity, Expression.Constant(property.Name));
            // Reading the value through a member access makes EF Core send it as a parameter (one cached query plan).
            var holder = Expression.Constant(new KeyValueHolder(values[i]));
            var value = Expression.Convert(Expression.Property(holder, nameof(KeyValueHolder.Value)), property.ClrType);
            var equal = Expression.Equal(column, value);
            body = body is null ? equal : Expression.AndAlso(body, equal);
        }
        return Expression.Lambda<Func<T, bool>>(body!, entity);
    }

    private static void EnsurePage(int page, int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
    }

    private sealed class KeyValueHolder(object? value)
    {
        public object? Value { get; } = value;
    }
}
