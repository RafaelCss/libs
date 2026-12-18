namespace Nucleo.Repository;

/// <summary>Unit of work: saves at once everything the repositories changed.</summary>
public interface IUnitOfWork
{
    /// <summary>The repository of <typeparamref name="T"/> in this unit of work.</summary>
    IRepository<T> Repository<T>() where T : class;

    /// <summary>Saves pending changes. Returns the number of rows affected.</summary>
    Task<int> CommitAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <paramref name="work"/> in a database transaction and saves and commits at the end.
    /// On error, rolls back the transaction and discards pending changes. When a transaction is already
    /// open, <paramref name="work"/> joins it and the outer call commits.
    /// </summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken = default);

    /// <summary>
    /// Discards changes not saved yet: added entities are dropped and modified or deleted ones go back to
    /// their original values. Entities already loaded stay attached.
    /// </summary>
    void DiscardChanges();
}
