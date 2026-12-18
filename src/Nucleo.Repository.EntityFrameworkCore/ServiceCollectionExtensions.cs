using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Nucleo.Repository.EntityFrameworkCore;

/// <summary>Registration of the EF Core repositories in an <see cref="IServiceCollection"/>.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IUnitOfWork"/>, <see cref="IRepository{T}"/> and <see cref="IReadRepository{T}"/>
    /// (scoped) over <typeparamref name="TContext"/>, which must already be registered with <c>AddDbContext</c>.
    /// Injected repositories and those from <c>uow.Repository&lt;T&gt;()</c> share the same context.
    /// </summary>
    public static IServiceCollection AddNucleoRepositories<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddScoped<IUnitOfWork, EfUnitOfWork<TContext>>();
        services.TryAddScoped(typeof(IRepository<>), typeof(UnitOfWorkRepository<>));
        services.TryAddScoped(typeof(IReadRepository<>), typeof(UnitOfWorkRepository<>));
        return services;
    }
}

/// <summary>Lets <c>IRepository&lt;T&gt;</c> be injected directly: delegates to the repository of the scope's unit of work.</summary>
internal sealed class UnitOfWorkRepository<T>(IUnitOfWork uow) : IRepository<T> where T : class
{
    private readonly IRepository<T> _inner = uow.Repository<T>();

    public Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default) => _inner.GetByIdAsync(id, cancellationToken);
    public Task<bool> ExistsAsync(object id, CancellationToken cancellationToken = default) => _inner.ExistsAsync(id, cancellationToken);
    public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) => _inner.GetAllAsync(cancellationToken);
    public Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => _inner.FindAsync(predicate, cancellationToken);
    public Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => _inner.FirstOrDefaultAsync(predicate, cancellationToken);
    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => _inner.AnyAsync(predicate, cancellationToken);
    public Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default) => _inner.CountAsync(predicate, cancellationToken);
    public Task<IReadOnlyList<T>> ListAsync(ISpecification<T> specification, CancellationToken cancellationToken = default) => _inner.ListAsync(specification, cancellationToken);
    public Task<IReadOnlyList<TResult>> ListAsync<TResult>(ISpecification<T, TResult> specification, CancellationToken cancellationToken = default) => _inner.ListAsync(specification, cancellationToken);
    public Task<T?> FirstOrDefaultAsync(ISpecification<T> specification, CancellationToken cancellationToken = default) => _inner.FirstOrDefaultAsync(specification, cancellationToken);
    public Task<TResult?> FirstOrDefaultAsync<TResult>(ISpecification<T, TResult> specification, CancellationToken cancellationToken = default) => _inner.FirstOrDefaultAsync(specification, cancellationToken);
    public Task<bool> AnyAsync(ISpecification<T> specification, CancellationToken cancellationToken = default) => _inner.AnyAsync(specification, cancellationToken);
    public Task<int> CountAsync(ISpecification<T> specification, CancellationToken cancellationToken = default) => _inner.CountAsync(specification, cancellationToken);
    public Task<PagedResult<T>> GetPagedAsync(ISpecification<T> specification, int page, int pageSize, CancellationToken cancellationToken = default) => _inner.GetPagedAsync(specification, page, pageSize, cancellationToken);
    public Task<PagedResult<TResult>> GetPagedAsync<TResult>(ISpecification<T, TResult> specification, int page, int pageSize, CancellationToken cancellationToken = default) => _inner.GetPagedAsync(specification, page, pageSize, cancellationToken);
    public IQueryable<T> Query() => _inner.Query();
    public IQueryable<T> QueryNoTracking() => _inner.QueryNoTracking();
    public void Add(T entity) => _inner.Add(entity);
    public Task AddAsync(T entity, CancellationToken cancellationToken = default) => _inner.AddAsync(entity, cancellationToken);
    public void AddRange(IEnumerable<T> entities) => _inner.AddRange(entities);
    public Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default) => _inner.AddRangeAsync(entities, cancellationToken);
    public void Update(T entity) => _inner.Update(entity);
    public void UpdateRange(IEnumerable<T> entities) => _inner.UpdateRange(entities);
    public void Remove(T entity) => _inner.Remove(entity);
    public void RemoveRange(IEnumerable<T> entities) => _inner.RemoveRange(entities);
    public Task<int> DeleteWhereAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => _inner.DeleteWhereAsync(predicate, cancellationToken);
}
