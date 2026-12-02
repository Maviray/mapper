using System.Linq.Expressions;
using System.Reflection;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Small reflection helpers shared by the mapping engine.
/// </summary>
internal static class ReflectionHelper
{
    /// <summary>
    /// Extracts the member name from a member-access lambda such as <c>x =&gt; x.Name</c>.
    /// Handles the <see cref="UnaryExpression"/> wrapper the compiler inserts when a value type
    /// member is implicitly boxed to the lambda return type. The member must belong to the lambda's
    /// parameter itself; a nested member such as <c>x =&gt; x.Inner.Name</c> is rejected, pointing to <c>ForPath</c>.
    /// </summary>
    public static string GetMemberName(LambdaExpression expression)
    {
        var body = expression.Body;

        if (body is UnaryExpression unary)
        {
            body = unary.Operand;
        }

        if (body is MemberExpression member)
        {
            // A cast of the parameter still selects one of its own members: in a helper constrained to an
            // interface but not to class, the compiler writes d => d.Id as d => ((IHasId)d).Id.
            var receiver = member.Expression;
            while (receiver is UnaryExpression
                   {
                       NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked or ExpressionType.TypeAs,
                   } cast)
            {
                receiver = cast.Operand;
            }

            if (receiver is ParameterExpression parameter && expression.Parameters.Contains(parameter))
            {
                return member.Member.Name;
            }

            throw new ArgumentException(
                $"Expression '{expression}' must select a member of the destination itself (e.g. x => x.Property). " +
                "Use ForPath for a nested member such as x => x.Inner.Property.",
                nameof(expression));
        }

        throw new ArgumentException(
            $@"Expression '{expression}' must be a member access expression (e.g. x => x.Property).",
            nameof(expression));
    }

    /// <summary>
    /// Extracts the property chain from a nested member-access lambda such as
    /// <c>dest =&gt; dest.Destination.Value</c>, returning the properties in declaration order
    /// (e.g. <c>[Destination, Value]</c>). Used by <c>ForPath</c>.
    /// </summary>
    public static IReadOnlyList<PropertyInfo> GetMemberPath(LambdaExpression expression)
    {
        var body = expression.Body;

        if (body is UnaryExpression unary)
        {
            body = unary.Operand;
        }

        var path = new List<PropertyInfo>();

        for (var current = body; current is MemberExpression member; current = member.Expression)
        {
            if (member.Member is not PropertyInfo property)
            {
                throw new ArgumentException(
                    $@"Expression '{expression}' must be a property-access chain (e.g. dest => dest.A.B).",
                    nameof(expression));
            }

            path.Add(property);
        }

        if (path.Count == 0)
        {
            throw new ArgumentException(
                $@"Expression '{expression}' must be a property-access chain (e.g. dest => dest.A.B).",
                nameof(expression));
        }

        path.Reverse();
        return path;
    }

    /// <summary>
    /// Returns the public, instance properties of a type, excluding indexers. Properties that are
    /// shadowed via <c>new</c> (so reflection reports the same name on both a base and a derived type)
    /// are de-duplicated case-insensitively, keeping the most-derived declaration.
    /// </summary>
    public static IEnumerable<PropertyInfo> GetMappableProperties(Type type)
        => type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetIndexParameters().Length == 0)
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => group
                .OrderByDescending(p => GetInheritanceDepth(p.DeclaringType))
                .First());

    private static int GetInheritanceDepth(Type? type)
    {
        var depth = 0;

        for (var current = type; current != null; current = current.BaseType)
        {
            depth++;
        }

        return depth;
    }
}
