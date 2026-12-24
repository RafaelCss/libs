namespace Nucleo.Repository;

/// <summary>One page of a larger result.</summary>
public sealed class PagedResult<T>
{
    /// <summary>Creates a page.</summary>
    /// <param name="items">The items of this page.</param>
    /// <param name="page">The page number, starting at 1.</param>
    /// <param name="pageSize">The maximum number of items per page.</param>
    /// <param name="totalCount">The number of items across all pages.</param>
    public PagedResult(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(totalCount);

        Items = items;
        Page = page;
        PageSize = pageSize;
        TotalCount = totalCount;
    }

    /// <summary>The items of this page.</summary>
    public IReadOnlyList<T> Items { get; }

    /// <summary>The page number, starting at 1.</summary>
    public int Page { get; }

    /// <summary>The maximum number of items per page.</summary>
    public int PageSize { get; }

    /// <summary>The number of items across all pages.</summary>
    public int TotalCount { get; }

    /// <summary>The number of pages (0 when there are no items).</summary>
    public int TotalPages => (int)((TotalCount + (long)PageSize - 1) / PageSize);

    /// <summary>Whether there is a page before this one.</summary>
    public bool HasPreviousPage => Page > 1;

    /// <summary>Whether there is a page after this one.</summary>
    public bool HasNextPage => Page < TotalPages;

    /// <summary>Creates a page for <paramref name="request"/>.</summary>
    public PagedResult(IReadOnlyList<T> items, PageRequest request, int totalCount)
        : this(items, Valid(request).Page, request.PageSize, totalCount)
    {
    }

    /// <summary>A page with no items and a total of zero.</summary>
    public static PagedResult<T> Empty(PageRequest request) => new([], request, 0);

    /// <summary>Converts the items, keeping the paging information.</summary>
    public PagedResult<TResult> Map<TResult>(Func<T, TResult> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return new PagedResult<TResult>(Items.Select(map).ToList(), Page, PageSize, TotalCount);
    }

    // default(PageRequest) has Page = 0 and PageSize = 0: refuse it with the usual message instead of a confusing one.
    private static PageRequest Valid(PageRequest request) =>
        request.PageSize < 1 ? throw new ArgumentException("Use PageRequest.Create to build the request.", nameof(request)) : request;
}
