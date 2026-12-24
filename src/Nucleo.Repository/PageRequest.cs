namespace Nucleo.Repository;

/// <summary>
/// A page asked for by a caller (for example from a query string), already made safe to use: the page starts at 1,
/// a missing or invalid size becomes <see cref="DefaultPageSize"/> and a size above <see cref="MaxPageSize"/> is capped.
/// </summary>
/// <remarks>
/// Build it straight from untrusted input; it never throws for bad values:
/// <code>var request = PageRequest.Create(page, pageSize);                 // 20 per page, at most 100
/// var request = PageRequest.Create(page, pageSize, defaultPageSize: 50, maxPageSize: 500);</code>
/// </remarks>
public readonly record struct PageRequest
{
    /// <summary>Page size used when the caller does not give one (or gives zero or less).</summary>
    public const int DefaultPageSize = 20;

    /// <summary>Largest page size accepted by default.</summary>
    public const int MaxPageSize = 100;

    private PageRequest(int page, int pageSize)
    {
        Page = page;
        PageSize = pageSize;
    }

    /// <summary>The page number, starting at 1.</summary>
    public int Page { get; }

    /// <summary>The number of items per page.</summary>
    public int PageSize { get; }

    /// <summary>How many items come before this page.</summary>
    public int Skip => (int)Math.Min(((long)Page - 1) * PageSize, int.MaxValue);

    /// <summary>The first page with the default size.</summary>
    public static PageRequest First => Create(1, DefaultPageSize);

    /// <summary>
    /// Normalizes <paramref name="page"/> and <paramref name="pageSize"/>: a page below 1 (or missing) becomes 1, a size
    /// below 1 (or missing) becomes <paramref name="defaultPageSize"/>, and a size above <paramref name="maxPageSize"/>
    /// becomes <paramref name="maxPageSize"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="defaultPageSize"/> or <paramref name="maxPageSize"/> is below 1.</exception>
    public static PageRequest Create(int? page, int? pageSize, int defaultPageSize = DefaultPageSize, int maxPageSize = MaxPageSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(defaultPageSize, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPageSize, 1);

        var size = pageSize is > 0 ? pageSize.Value : defaultPageSize;
        return new PageRequest(page is > 0 ? page.Value : 1, Math.Min(size, maxPageSize));
    }
}
