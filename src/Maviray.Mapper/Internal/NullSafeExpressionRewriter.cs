using System.Linq.Expressions;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Rewrites a <c>MapFrom</c> selector so that member-access and instance-method chains short-circuit
/// to <c>null</c> instead of throwing a <see cref="NullReferenceException"/> when an intermediate link
/// is <c>null</c>. For example <c>src =&gt; src.Address.City</c> yields <c>null</c> (rather than throwing)
/// when <c>src.Address</c> is <c>null</c>, making every <c>MapFrom</c> expression null-safe automatically.
/// </summary>
/// <remarks>
/// The guards are <em>hoisted</em> to wrap the whole selector rather than lifting each member access to
/// its nullable form in place: every nullable receiver in the chain is bound to a local and null-checked,
/// and if any is <c>null</c> the entire selector yields <c>null</c> (boxed to <see cref="object"/>). This
/// keeps the original node types intact — crucially, a value-type member fed into an enclosing method or
/// constructor call (e.g. <c>src =&gt; Convert(src.Request.Kind)</c> where <c>Kind</c> is an enum) is not
/// rewritten to <see cref="Nullable{T}"/>, which would otherwise break the call's parameter type.
/// Receivers are bound to locals, so an expression is never evaluated twice and side-effecting calls in a
/// chain run at most once. Selectors with no nullable receiver (e.g. <c>src =&gt; src.Name</c>) are left
/// untouched.
/// </remarks>
internal static class NullSafeExpressionRewriter
{
    /// <summary>
    /// Rewrites <paramref name="expression"/> into a null-safe selector whose body is boxed to
    /// <see cref="object"/>, ready to back a <see cref="MemberConfiguration.ValueResolver"/>.
    /// </summary>
    public static Expression<Func<TSource, object>> Rewrite<TSource, TSourceMember>(
        Expression<Func<TSource, TSourceMember>> expression)
    {
        var visitor = new Visitor();
        var body = visitor.Visit(expression.Body);

        // Box the (type-preserved) body to object, then wrap it in the hoisted guards. Each guard
        // short-circuits the whole selector to a null object when its receiver is null.
        Expression boxed = body.Type == typeof(object) ? body : Expression.Convert(body, typeof(object));
        var result = Guard(boxed, visitor.Guards, Expression.Constant(null, typeof(object)));

        return Expression.Lambda<Func<TSource, object>>(result, expression.Parameters);
    }

    /// <summary>
    /// Wraps <paramref name="body"/> in <paramref name="guards"/>, outermost first. Each guard binds its receiver
    /// to a local and yields <paramref name="whenNull"/>, which has the body's type, when the receiver is <c>null</c>.
    /// </summary>
    private static Expression Guard(
        Expression body,
        List<(ParameterExpression Local, Expression Value)> guards,
        Expression whenNull)
    {
        var result = body;

        for (var i = guards.Count - 1; i >= 0; i--)
        {
            var (local, value) = guards[i];
            result = Expression.Block(
                body.Type,
                new[] { local },
                Expression.Assign(local, value),
                Expression.Condition(
                    Expression.Equal(local, Expression.Constant(null, local.Type)),
                    whenNull,
                    result));
        }

        return result;
    }

    private sealed class Visitor : ExpressionVisitor
    {
        /// <summary>
        /// Nullable receivers of the scope being visited, bound to locals, in evaluation order (outermost first).
        /// After the visit, the selector's own scope.
        /// </summary>
        public List<(ParameterExpression Local, Expression Value)> Guards { get; private set; } = new();

        /// <summary>
        /// A lambda inside the selector, such as the one passed to <c>Select</c>, guards its own chains: its
        /// parameters exist only inside it, so its guards can't be hoisted to the selector.
        /// </summary>
        protected override Expression VisitLambda<T>(Expression<T> node)
            => node.Update(VisitScoped(node.Body), node.Parameters);

        /// <summary>
        /// Visits <paramref name="node"/> with guards of its own, so that a null link inside it yields the default
        /// of its type there, instead of short-circuiting the enclosing scope.
        /// </summary>
        private Expression VisitScoped(Expression node)
        {
            var enclosing = Guards;
            Guards = new();
            var visited = Visit(node);
            var own = Guards;
            Guards = enclosing;

            return Guard(visited, own, Expression.Default(visited.Type));
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Expression == null)
            {
                // Static member access — nothing to guard.
                return base.VisitMember(node);
            }

            return node.Update(Bind(Visit(node.Expression)));
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            var arguments = Visit(node.Arguments);

            if (node.Object == null)
            {
                // Static (including extension) method — no instance to guard.
                return node.Update(null, arguments);
            }

            return node.Update(Bind(Visit(node.Object)), arguments);
        }

        /// <summary>
        /// Binds a chain receiver to a guarded local when it can be <c>null</c>, returning the local in its
        /// place; otherwise returns the receiver unchanged. The root parameter and non-null constants can
        /// never be <c>null</c>, and a non-nullable value type never is, so those are left as-is.
        /// </summary>
        private Expression Bind(Expression receiver)
        {
            if (receiver is ParameterExpression
                || (receiver is ConstantExpression constant && constant.Value != null)
                || !CanBeNull(receiver.Type))
            {
                return receiver;
            }

            var local = Expression.Variable(receiver.Type);
            Guards.Add((local, receiver));
            return local;
        }

        private static bool CanBeNull(Type type)
            => !type.IsValueType || Nullable.GetUnderlyingType(type) != null;
    }
}
