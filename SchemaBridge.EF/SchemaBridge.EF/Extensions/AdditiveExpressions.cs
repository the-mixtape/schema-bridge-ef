using System.Linq.Expressions;
using MoreLinq.Extensions;

namespace SchemaBridge.EF.Extensions;

/// <summary>
/// https://wildmichael.github.io/programming/2020/10/23/dynamically-generating-linq-expressions.html
/// </summary>
public static class AdditiveExpressions
{
    public static IQueryable<TEntity> WhereCompositeKeyContainedInSafe<TEntity, TKey1, TKey2>(
        this IQueryable<TEntity> query,
        Expression<Func<TEntity, TKey1>> key1Expression,
        Expression<Func<TEntity, TKey2>> key2Expression,
        IEnumerable<Tuple<TKey1, TKey2>> keysToFind,
        int batchSize = 1000,
        bool isNotTake = false,
        bool isEmptyKeyReturnEmpty = false)
    {
        if (keysToFind == null)
            throw new ArgumentNullException(nameof(keysToFind));
        if (!keysToFind.Any())
            return isEmptyKeyReturnEmpty
                ? query.Where(_ => false)
                : query;

        // Параметр для всех лямбд
        var parameter = Expression.Parameter(typeof(TEntity), "e");
        var replacer = new ParamReplacer(parameter);
        var key1Body = replacer.Visit(key1Expression.Body);
        var key2Body = replacer.Visit(key2Expression.Body);

        bool firstBatch = true;
        IQueryable<TEntity> resultQuery = null;

        foreach (var batch in keysToFind.Batch(batchSize))
        {
            Expression batchPredicate = null;
            foreach (var (k1, k2) in batch)
            {
                var expr = Expression.AndAlso(
                    Expression.Equal(key1Body, Expression.Constant(k1, typeof(TKey1))),
                    Expression.Equal(key2Body, Expression.Constant(k2, typeof(TKey2))));
                batchPredicate = batchPredicate == null
                    ? expr
                    : Expression.OrElse(batchPredicate, expr);
            }

            if (batchPredicate == null)
                continue;

            if (isNotTake)
                batchPredicate = Expression.Not(batchPredicate);

            var lambda = Expression.Lambda<Func<TEntity, bool>>(batchPredicate, parameter);
            var filtered = query.Where(lambda);

            if (firstBatch)
            {
                resultQuery = filtered;
                firstBatch = false;
            }
            else
            {
                resultQuery = resultQuery.Concat(filtered);
            }
        }

        if (resultQuery == null)
            return isEmptyKeyReturnEmpty
                ? query.Where(_ => false)
                : query;

        return resultQuery;
    }

    /// <summary>
    ///  
    /// </summary>
    /// <typeparam name="TEntity"></typeparam>
    /// <typeparam name="TKey1"></typeparam>
    /// <typeparam name="TKey2"></typeparam>
    /// <param name="source"></param>
    /// <param name="key1Selector"></param>
    /// <param name="key2Selector"></param>
    /// <param name="keysToFind"></param>
    /// <returns></returns>
    public static IEnumerable<TEntity> WhereCompositeKeyContainedIn<TEntity, TKey1, TKey2>(
        this IEnumerable<TEntity> source,
        Func<TEntity, TKey1> key1Selector,
        Func<TEntity, TKey2> key2Selector,
        IEnumerable<Tuple<TKey1, TKey2>> keysToFind,
        bool isNot)
    {
        var keySet = new HashSet<(TKey1, TKey2)>(keysToFind.Select(k => (k.Item1, k.Item2)));

        return isNot
            ? source.Where(entity => !keySet.Contains((key1Selector(entity), key2Selector(entity))))
            : source.Where(entity => keySet.Contains((key1Selector(entity), key2Selector(entity))));
    }
}

sealed class ParamReplacer : ExpressionVisitor
{
    private readonly ParameterExpression _param;

    internal ParamReplacer(ParameterExpression param)
    {
        _param = param;
    }

    protected override Expression VisitMember(MemberExpression node)
    {
        return node.Expression.NodeType == ExpressionType.Parameter
            ? Expression.MakeMemberAccess(_param, node.Member)
            : base.VisitMember(node);
    }
}