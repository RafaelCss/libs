using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace Nucleo.Repository.EntityFrameworkCore;

/// <summary>Applies a whole specification to an EF Core query, including includes and tracking options.</summary>
public static class EfSpecificationEvaluator
{
    private static readonly MethodInfo IncludeMethod = typeof(EntityFrameworkQueryableExtensions)
        .GetMethods()
        .Single(m => m.Name == nameof(EntityFrameworkQueryableExtensions.Include)
                     && m.GetGenericArguments().Length == 2
                     && m.GetParameters()[1].ParameterType.IsGenericType);

    /// <summary>Applies includes, tracking, split query, filters, ordering and (optionally) paging.</summary>
    public static IQueryable<T> Apply<T>(IQueryable<T> query, ISpecification<T> specification, bool applyPaging = true) where T : class
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(specification);

        foreach (var include in specification.Includes)
        {
            // x => (object)x.Nav becomes x => x.Nav, the shape EF Core's Include expects.
            var body = include.Body is UnaryExpression { NodeType: ExpressionType.Convert } u && u.Type == typeof(object) ? u.Operand : include.Body;
            var navigation = Expression.Lambda(body, include.Parameters);
            query = (IQueryable<T>)IncludeMethod.MakeGenericMethod(typeof(T), body.Type).Invoke(null, [query, navigation])!;
        }
        foreach (var path in specification.IncludeStrings)
            query = query.Include(path);

        if (specification.AsNoTracking) query = query.AsNoTracking();
        if (specification.AsSplitQuery) query = query.AsSplitQuery();

        return SpecificationEvaluator.Apply(query, specification, applyPaging);
    }

    /// <summary>Applies the specification and its projection.</summary>
    public static IQueryable<TResult> Apply<T, TResult>(IQueryable<T> query, ISpecification<T, TResult> specification, bool applyPaging = true)
        where T : class
        => Apply(query, (ISpecification<T>)specification, applyPaging).Select(specification.Selector);
}
