using System.Linq.Expressions;
using System.Reflection;

namespace Nucleo.Repository;

/// <summary>
/// Applies the ORM-independent parts of a specification (filters, ordering, paging, projection) to any
/// <see cref="IQueryable{T}"/>. Includes and tracking options are left to the ORM implementation.
/// Useful for repository implementations and for testing specifications against in-memory lists.
/// </summary>
public static class SpecificationEvaluator
{
    private static readonly MethodInfo OrderByMethod = QueryableMethod(nameof(Queryable.OrderBy));
    private static readonly MethodInfo OrderByDescendingMethod = QueryableMethod(nameof(Queryable.OrderByDescending));
    private static readonly MethodInfo ThenByMethod = QueryableMethod(nameof(Queryable.ThenBy));
    private static readonly MethodInfo ThenByDescendingMethod = QueryableMethod(nameof(Queryable.ThenByDescending));

    /// <summary>Applies only the filters of <paramref name="specification"/>. Use it for counts.</summary>
    public static IQueryable<T> ApplyCriteria<T>(IQueryable<T> query, ISpecification<T> specification) where T : class
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(specification);
        foreach (var criteria in specification.Criteria)
            query = query.Where(criteria);
        return query;
    }

    /// <summary>Applies filters, ordering and, when <paramref name="applyPaging"/> is true, Skip/Take.</summary>
    public static IQueryable<T> Apply<T>(IQueryable<T> query, ISpecification<T> specification, bool applyPaging = true) where T : class
    {
        query = ApplyCriteria(query, specification);
        query = ApplyOrdering(query, specification.OrderBy);

        if (applyPaging)
        {
            if (specification.Skip is > 0) query = query.Skip(specification.Skip.Value);
            if (specification.Take is { } take) query = query.Take(take);
        }
        return query;
    }

    /// <summary>Applies the specification and its projection.</summary>
    public static IQueryable<TResult> Apply<T, TResult>(IQueryable<T> query, ISpecification<T, TResult> specification, bool applyPaging = true)
        where T : class
        => Apply(query, (ISpecification<T>)specification, applyPaging).Select(specification.Selector);

    private static IQueryable<T> ApplyOrdering<T>(IQueryable<T> query, IReadOnlyList<OrderExpression<T>> orderBy)
    {
        for (var i = 0; i < orderBy.Count; i++)
        {
            var (key, descending) = (orderBy[i].KeySelector, orderBy[i].Descending);
            var method = i == 0
                ? (descending ? OrderByDescendingMethod : OrderByMethod)
                : (descending ? ThenByDescendingMethod : ThenByMethod);

            // x => (object)x.Prop becomes x => x.Prop, so every LINQ provider sees the real key type.
            var body = StripObjectConversion(key.Body);
            var typedKey = Expression.Lambda(body, key.Parameters);
            query = (IQueryable<T>)method.MakeGenericMethod(typeof(T), body.Type).Invoke(null, [query, typedKey])!;
        }
        return query;
    }

    internal static Expression StripObjectConversion(Expression body)
        => body is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } unary && unary.Type == typeof(object)
            ? unary.Operand
            : body;

    private static MethodInfo QueryableMethod(string name)
        => typeof(Queryable).GetMethods().Single(m => m.Name == name && m.GetParameters().Length == 2);
}
