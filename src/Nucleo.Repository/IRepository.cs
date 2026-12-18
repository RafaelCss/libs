using System.Linq.Expressions;

namespace Nucleo.Repository;

/// <summary>Reads entities of type <typeparamref name="T"/>.</summary>
public interface IReadRepository<T> where T : class
{
    /// <summary>Finds an entity by primary key. For a composite key, pass an <c>object[]</c> with the parts in key order.</summary>
    Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default);

    /// <summary>Whether an entity with this primary key exists, without loading it.</summary>
    Task<bool> ExistsAsync(object id, CancellationToken cancellationToken = default);

    /// <summary>All entities, read without change tracking. Prefer a specification with paging for large tables.</summary>
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Entities matching <paramref name="predicate"/> (tracked).</summary>
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    /// <summary>The first entity matching <paramref name="predicate"/>, or <see langword="null"/>.</summary>
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    /// <summary>Whether any entity matches <paramref name="predicate"/>.</summary>
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    /// <summary>The number of entities matching <paramref name="predicate"/> (all when <see langword="null"/>).</summary>
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default);

    /// <summary>Entities matching <paramref name="specification"/>.</summary>
    Task<IReadOnlyList<T>> ListAsync(ISpecification<T> specification, CancellationToken cancellationToken = default);

    /// <summary>Projected results of <paramref name="specification"/>.</summary>
    Task<IReadOnlyList<TResult>> ListAsync<TResult>(ISpecification<T, TResult> specification, CancellationToken cancellationToken = default);

    /// <summary>The first entity matching <paramref name="specification"/>, or <see langword="null"/>.</summary>
    Task<T?> FirstOrDefaultAsync(ISpecification<T> specification, CancellationToken cancellationToken = default);

    /// <summary>The first projected result of <paramref name="specification"/>, or the default value.</summary>
    Task<TResult?> FirstOrDefaultAsync<TResult>(ISpecification<T, TResult> specification, CancellationToken cancellationToken = default);

    /// <summary>Whether any entity matches the filters of <paramref name="specification"/>.</summary>
    Task<bool> AnyAsync(ISpecification<T> specification, CancellationToken cancellationToken = default);

    /// <summary>The number of entities matching the filters of <paramref name="specification"/> (paging is ignored).</summary>
    Task<int> CountAsync(ISpecification<T> specification, CancellationToken cancellationToken = default);

    /// <summary>
    /// Page <paramref name="page"/> (1-based) of the entities matching <paramref name="specification"/>, with the
    /// total count. The specification's own Skip/Take are ignored. Give it an order for stable pages.
    /// </summary>
    Task<PagedResult<T>> GetPagedAsync(ISpecification<T> specification, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Page <paramref name="page"/> (1-based) of the projected results of <paramref name="specification"/>.</summary>
    Task<PagedResult<TResult>> GetPagedAsync<TResult>(ISpecification<T, TResult> specification, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Free query with change tracking. For reads, prefer <see cref="QueryNoTracking"/>.</summary>
    IQueryable<T> Query();

    /// <summary>Free query without change tracking.</summary>
    IQueryable<T> QueryNoTracking();
}

/// <summary>
/// Reads and writes entities of type <typeparamref name="T"/>. Changes are saved by
/// <see cref="IUnitOfWork.CommitAsync"/>, except <see cref="DeleteWhereAsync"/>, which runs immediately.
/// </summary>
public interface IRepository<T> : IReadRepository<T> where T : class
{
    /// <summary>Marks <paramref name="entity"/> to be inserted.</summary>
    void Add(T entity);

    /// <summary>
    /// Marks <paramref name="entity"/> to be inserted. Use it instead of <see cref="Add"/> when key generation
    /// needs the database (e.g. EF Core HiLo).
    /// </summary>
    Task AddAsync(T entity, CancellationToken cancellationToken = default);

    /// <summary>Marks <paramref name="entities"/> to be inserted.</summary>
    void AddRange(IEnumerable<T> entities);

    /// <summary>Marks <paramref name="entities"/> to be inserted. See <see cref="AddAsync"/>.</summary>
    Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);

    /// <summary>Marks <paramref name="entity"/> as modified (not needed for entities that are already tracked).</summary>
    void Update(T entity);

    /// <summary>Marks <paramref name="entities"/> as modified.</summary>
    void UpdateRange(IEnumerable<T> entities);

    /// <summary>Marks <paramref name="entity"/> to be deleted.</summary>
    void Remove(T entity);

    /// <summary>Marks <paramref name="entities"/> to be deleted.</summary>
    void RemoveRange(IEnumerable<T> entities);

    /// <summary>
    /// Deletes every entity matching <paramref name="predicate"/> in a single database command, right away
    /// (not on commit) and without loading them. Entities already loaded are not updated.
    /// Returns the number of rows deleted.
    /// </summary>
    Task<int> DeleteWhereAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
}
