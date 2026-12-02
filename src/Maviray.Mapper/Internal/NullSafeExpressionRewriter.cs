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
        Expression result = body.Type == typeof(object) ? body : Expression.Convert(body, typeof(object));

        var guards = visitor.Guards;
        for (var i = guards.Count - 1; i >= 0; i--)
        {
            var (local, value) = guards[i];
            result = Expression.Block(
                typeof(object),
                new[] { local },
                Expression.Assign(local, value),
                Expression.Condition(
                    Expression.Equal(local, Expression.Constant(null, local.Type)),
                    Expression.Constant(null, typeof(object)),
                    result));
        }

        return Expression.Lambda<Func<TSource, object>>(result, expression.Parameters);
    }

    private sealed class Visitor : ExpressionVisitor
    {
        /// <summary>Nullable receivers bound to locals, in evaluation order (outermost first).</summary>
        public List<(ParameterExpression Local, Expression Value)> Guards { get; } = new();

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
