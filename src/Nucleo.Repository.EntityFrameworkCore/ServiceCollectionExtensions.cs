using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Nucleo.Repository.EntityFrameworkCore;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registra <see cref="IUnitOfWork"/>, <see cref="IRepository{T}"/> e <see cref="IReadRepository{T}"/>
    /// (scoped) sobre o <typeparamref name="TContext"/> já registrado com AddDbContext.
    /// Repositórios injetados e os de <c>uow.Repository&lt;T&gt;()</c> são a mesma instância.
    /// </summary>
    public static IServiceCollection AddNucleoRepositories<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        services.TryAddScoped<IUnitOfWork, EfUnitOfWork<TContext>>();
        services.TryAddScoped(typeof(IRepository<>), typeof(UnitOfWorkRepository<>));
        services.TryAddScoped(typeof(IReadRepository<>), typeof(UnitOfWorkRepository<>));
        return services;
    }
}

/// <summary>Permite injetar IRepository&lt;T&gt; direto: delega ao repositório da unidade de trabalho do escopo.</summary>
internal sealed class UnitOfWorkRepository<T>(IUnitOfWork uow) : IRepository<T> where T : class
{
    private readonly IRepository<T> _inner = uow.Repository<T>();

    public Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default) => _inner.GetByIdAsync(id, cancellationToken);
    public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) => _inner.GetAllAsync(cancellationToken);
    public Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => _inner.FindAsync(predicate, cancellationToken);
    public Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => _inner.FirstOrDefaultAsync(predicate, cancellationToken);
    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => _inner.AnyAsync(predicate, cancellationToken);
    public Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default) => _inner.CountAsync(predicate, cancellationToken);
    public IQueryable<T> Query() => _inner.Query();
    public IQueryable<T> QueryNoTracking() => _inner.QueryNoTracking();
    public void Add(T entity) => _inner.Add(entity);
    public void AddRange(IEnumerable<T> entities) => _inner.AddRange(entities);
    public void Update(T entity) => _inner.Update(entity);
    public void Remove(T entity) => _inner.Remove(entity);
    public void RemoveRange(IEnumerable<T> entities) => _inner.RemoveRange(entities);
}
