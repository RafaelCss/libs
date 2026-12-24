using Microsoft.EntityFrameworkCore;

namespace Nucleo.Repository.EntityFrameworkCore;

/// <summary>Paging for any EF Core query, with or without the repository.</summary>
public static class QueryablePagingExtensions
{
    /// <summary>
    /// Runs <paramref name="query"/> as page <paramref name="request"/>: one COUNT and, when there is something on the
    /// page, one query with OFFSET/LIMIT. Order the query first (<c>OrderBy</c>), or the database may return the rows of
    /// a page in any order and repeat or skip rows between pages.
    /// </summary>
    /// <example>
    /// <code>var page = await db.Orders.Where(o => o.CustomerId == id)
    ///     .OrderByDescending(o => o.CreatedAt).ThenBy(o => o.Id)
    ///     .Select(o => new OrderDto(o.Id, o.Total))
    ///     .ToPagedResultAsync(PageRequest.Create(pageQuery, sizeQuery), ct);</code>
    /// </example>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query, PageRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (request.PageSize < 1) throw new ArgumentException("Use PageRequest.Create to build the request.", nameof(request));
        var total = await query.CountAsync(cancellationToken);
        if (total == 0 || request.Skip >= total) return new PagedResult<T>([], request, total);

        var items = await query.Skip(request.Skip).Take(request.PageSize).ToListAsync(cancellationToken);
        return new PagedResult<T>(items, request, total);
    }
}
