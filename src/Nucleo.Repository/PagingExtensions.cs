namespace Nucleo.Repository;

/// <summary>Paging helpers for code that already has the items in memory or works through the repository contracts.</summary>
public static class PagingExtensions
{
    /// <summary>
    /// Page <paramref name="request"/> of an in-memory sequence (for example a list fetched from another service).
    /// The sequence is enumerated once.
    /// </summary>
    public static PagedResult<T> ToPagedResult<T>(this IEnumerable<T> source, PageRequest request)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (request.PageSize < 1) throw new ArgumentException("Use PageRequest.Create to build the request.", nameof(request));
        var all = source as IReadOnlyCollection<T> ?? source.ToList();
        return new PagedResult<T>(all.Skip(request.Skip).Take(request.PageSize).ToList(), request, all.Count);
    }

    /// <summary>Same as <see cref="IReadRepository{T}.GetPagedAsync(ISpecification{T}, int, int, CancellationToken)"/>, taking a <see cref="PageRequest"/>.</summary>
    public static Task<PagedResult<T>> GetPagedAsync<T>(this IReadRepository<T> repository, ISpecification<T> specification,
        PageRequest request, CancellationToken cancellationToken = default) where T : class
    {
        ArgumentNullException.ThrowIfNull(repository);
        return repository.GetPagedAsync(specification, request.Page, request.PageSize, cancellationToken);
    }

    /// <summary>Same as <see cref="IReadRepository{T}.GetPagedAsync{TResult}(ISpecification{T, TResult}, int, int, CancellationToken)"/>, taking a <see cref="PageRequest"/>.</summary>
    public static Task<PagedResult<TResult>> GetPagedAsync<T, TResult>(this IReadRepository<T> repository, ISpecification<T, TResult> specification,
        PageRequest request, CancellationToken cancellationToken = default) where T : class
    {
        ArgumentNullException.ThrowIfNull(repository);
        return repository.GetPagedAsync(specification, request.Page, request.PageSize, cancellationToken);
    }
}
