using System.Linq.Expressions;

namespace Nucleo.Repository;

/// <summary>Leitura de uma entidade. Consultas de listagem não rastreiam alterações.</summary>
public interface IReadRepository<T> where T : class
{
    /// <summary>Busca pela chave primária (composta: informe as partes na ordem da chave).</summary>
    Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default);

    /// <summary>Consulta livre (com rastreamento). Para leitura, prefira <see cref="QueryNoTracking"/>.</summary>
    IQueryable<T> Query();
    IQueryable<T> QueryNoTracking();
}

/// <summary>
/// Repositório genérico. As alterações só vão para o banco no
/// <see cref="IUnitOfWork.CommitAsync"/>.
/// </summary>
public interface IRepository<T> : IReadRepository<T> where T : class
{
    void Add(T entity);
    void AddRange(IEnumerable<T> entities);
    void Update(T entity);
    void Remove(T entity);
    void RemoveRange(IEnumerable<T> entities);
}
