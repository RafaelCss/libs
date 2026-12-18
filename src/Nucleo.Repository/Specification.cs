using System.Linq.Expressions;

namespace Nucleo.Repository;

/// <summary>An ordering step of a specification.</summary>
/// <param name="KeySelector">The key to order by.</param>
/// <param name="Descending"><see langword="true"/> for descending order.</param>
public sealed record OrderExpression<T>(Expression<Func<T, object?>> KeySelector, bool Descending);

/// <summary>
/// A reusable query: filters, includes, ordering, paging and tracking options. Repositories apply it with
/// <c>ListAsync</c>, <c>FirstOrDefaultAsync</c>, <c>CountAsync</c>, <c>AnyAsync</c> and <c>GetPagedAsync</c>.
/// Build one with <see cref="Specification{T}"/>.
/// </summary>
public interface ISpecification<T> where T : class
{
    /// <summary>Filters, combined with AND.</summary>
    IReadOnlyList<Expression<Func<T, bool>>> Criteria { get; }

    /// <summary>Related data to load.</summary>
    IReadOnlyList<Expression<Func<T, object?>>> Includes { get; }

    /// <summary>Related data to load, as dotted paths (<c>"Items.Product"</c>).</summary>
    IReadOnlyList<string> IncludeStrings { get; }

    /// <summary>Ordering steps: the first is the primary order, the next ones break ties.</summary>
    IReadOnlyList<OrderExpression<T>> OrderBy { get; }

    /// <summary>Number of items to skip, if any.</summary>
    int? Skip { get; }

    /// <summary>Maximum number of items to return, if any.</summary>
    int? Take { get; }

    /// <summary>Whether the results are read without change tracking.</summary>
    bool AsNoTracking { get; }

    /// <summary>Whether collections are loaded with separate queries (EF Core split queries).</summary>
    bool AsSplitQuery { get; }
}

/// <summary>A specification that projects each entity into a <typeparamref name="TResult"/>.</summary>
public interface ISpecification<T, TResult> : ISpecification<T> where T : class
{
    /// <summary>The projection.</summary>
    Expression<Func<T, TResult>> Selector { get; }
}

/// <summary>Entry point to build specifications inline.</summary>
public static class Specification
{
    /// <summary>Starts an empty specification for <typeparamref name="T"/>.</summary>
    /// <example>
    /// <code>
    /// var spec = Specification.For&lt;Order&gt;()
    ///     .Where(o =&gt; o.Status == Status.Open)
    ///     .Include(o =&gt; o.Items)
    ///     .OrderByDescending(o =&gt; o.CreatedAt);
    /// </code>
    /// </example>
    public static Specification<T> For<T>() where T : class => new();
}

/// <summary>
/// Fluent builder for <see cref="ISpecification{T}"/>. Use it inline through <see cref="Specification.For{T}"/>,
/// or inherit from it and call the methods in the constructor to name a query:
/// <code>
/// public sealed class OpenOrders : Specification&lt;Order&gt;
/// {
///     public OpenOrders() =&gt; Where(o =&gt; o.Status == Status.Open).OrderBy(o =&gt; o.CreatedAt);
/// }
/// </code>
/// </summary>
public class Specification<T> : ISpecification<T> where T : class
{
    private readonly List<Expression<Func<T, bool>>> _criteria = [];
    private readonly List<Expression<Func<T, object?>>> _includes = [];
    private readonly List<string> _includeStrings = [];
    private readonly List<OrderExpression<T>> _orderBy = [];
    private int? _skip;
    private int? _take;
    private bool _asNoTracking;
    private bool _asSplitQuery;

    /// <summary>Creates an empty specification (no filter: every entity).</summary>
    public Specification() { }

    /// <summary>Copies <paramref name="source"/>.</summary>
    protected Specification(ISpecification<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _criteria.AddRange(source.Criteria);
        _includes.AddRange(source.Includes);
        _includeStrings.AddRange(source.IncludeStrings);
        _orderBy.AddRange(source.OrderBy);
        _skip = source.Skip;
        _take = source.Take;
        _asNoTracking = source.AsNoTracking;
        _asSplitQuery = source.AsSplitQuery;
    }

    IReadOnlyList<Expression<Func<T, bool>>> ISpecification<T>.Criteria => _criteria;
    IReadOnlyList<Expression<Func<T, object?>>> ISpecification<T>.Includes => _includes;
    IReadOnlyList<string> ISpecification<T>.IncludeStrings => _includeStrings;
    IReadOnlyList<OrderExpression<T>> ISpecification<T>.OrderBy => _orderBy;
    int? ISpecification<T>.Skip => _skip;
    int? ISpecification<T>.Take => _take;
    bool ISpecification<T>.AsNoTracking => _asNoTracking;
    bool ISpecification<T>.AsSplitQuery => _asSplitQuery;

    /// <summary>Adds a filter. Several calls are combined with AND.</summary>
    public Specification<T> Where(Expression<Func<T, bool>> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        _criteria.Add(predicate);
        return this;
    }

    /// <summary>Loads related data.</summary>
    public Specification<T> Include(Expression<Func<T, object?>> navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        _includes.Add(navigation);
        return this;
    }

    /// <summary>Loads related data by a dotted path, for nested levels: <c>Include("Items.Product")</c>.</summary>
    public Specification<T> Include(string navigationPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(navigationPath);
        _includeStrings.Add(navigationPath);
        return this;
    }

    /// <summary>Orders ascending by <paramref name="key"/>, replacing any previous ordering.</summary>
    public Specification<T> OrderBy(Expression<Func<T, object?>> key) => SetOrder(key, descending: false);

    /// <summary>Orders descending by <paramref name="key"/>, replacing any previous ordering.</summary>
    public Specification<T> OrderByDescending(Expression<Func<T, object?>> key) => SetOrder(key, descending: true);

    /// <summary>Adds an ascending tie-breaker after <see cref="OrderBy"/>.</summary>
    public Specification<T> ThenBy(Expression<Func<T, object?>> key) => AddOrder(key, descending: false);

    /// <summary>Adds a descending tie-breaker after <see cref="OrderBy"/>.</summary>
    public Specification<T> ThenByDescending(Expression<Func<T, object?>> key) => AddOrder(key, descending: true);

    /// <summary>Skips the first <paramref name="count"/> items.</summary>
    public Specification<T> Skip(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        _skip = count;
        return this;
    }

    /// <summary>Returns at most <paramref name="count"/> items.</summary>
    public Specification<T> Take(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        _take = count;
        return this;
    }

    /// <summary>Returns page <paramref name="page"/> (1-based) of <paramref name="pageSize"/> items. Set an order too.</summary>
    public Specification<T> Paginate(int page, int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        _skip = (page - 1) * pageSize;
        _take = pageSize;
        return this;
    }

    /// <summary>Reads without change tracking (faster; changes to the results are not saved).</summary>
    public Specification<T> AsNoTracking(bool enabled = true)
    {
        _asNoTracking = enabled;
        return this;
    }

    /// <summary>Loads included collections with separate queries (EF Core split queries).</summary>
    public Specification<T> AsSplitQuery(bool enabled = true)
    {
        _asSplitQuery = enabled;
        return this;
    }

    /// <summary>Returns a copy of this specification that projects each entity with <paramref name="selector"/>.</summary>
    public Specification<T, TResult> Select<TResult>(Expression<Func<T, TResult>> selector) => new(this, selector);

    private Specification<T> SetOrder(Expression<Func<T, object?>> key, bool descending)
    {
        ArgumentNullException.ThrowIfNull(key);
        _orderBy.Clear();
        _orderBy.Add(new OrderExpression<T>(key, descending));
        return this;
    }

    private Specification<T> AddOrder(Expression<Func<T, object?>> key, bool descending)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (_orderBy.Count == 0)
            throw new InvalidOperationException("Call OrderBy or OrderByDescending before ThenBy.");
        _orderBy.Add(new OrderExpression<T>(key, descending));
        return this;
    }
}

/// <summary>
/// A specification with a projection. Inherit from it to name a projected query:
/// <code>
/// public sealed class OrderSummaries() : Specification&lt;Order, OrderSummary&gt;(o =&gt; new OrderSummary(o.Id, o.Total))
/// {
///     // call Where/OrderBy here if needed
/// }
/// </code>
/// </summary>
public class Specification<T, TResult> : Specification<T>, ISpecification<T, TResult> where T : class
{
    /// <summary>Creates a specification that projects with <paramref name="selector"/>.</summary>
    public Specification(Expression<Func<T, TResult>> selector)
        => Selector = selector ?? throw new ArgumentNullException(nameof(selector));

    /// <summary>Copies <paramref name="source"/> and adds <paramref name="selector"/>.</summary>
    public Specification(ISpecification<T> source, Expression<Func<T, TResult>> selector) : base(source)
        => Selector = selector ?? throw new ArgumentNullException(nameof(selector));

    /// <inheritdoc />
    public Expression<Func<T, TResult>> Selector { get; }
}
