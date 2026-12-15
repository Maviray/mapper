using System.Diagnostics.CodeAnalysis;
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
    /// Reads the property chain of a <c>ForPath</c> lambda such as <c>dest =&gt; dest.Destination.Value</c>, in order from
    /// the destination (e.g. <c>[Destination, Value]</c>). It succeeds only for a chain of one or more instance
    /// properties that ends at the lambda's parameter, after a cast around the whole body. The parameter may be cast to
    /// a type its own type is assignable to, as the compiler writes in a generic helper. A static property, a field, a
    /// method call, an indexer, an array element or length, any other cast, or a captured variable fails (CP-06).
    /// </summary>
    public static bool TryGetMemberPath(
        LambdaExpression expression,
        [NotNullWhen(true)] out IReadOnlyList<PropertyInfo>? path)
    {
        path = null;
        var parameter = expression.Parameters[0];
        var current = expression.Body;

        if (current is UnaryExpression wholeBody && IsCast(wholeBody))
        {
            current = wholeBody.Operand;
        }

        var properties = new List<PropertyInfo>();

        while (current is MemberExpression { Member: PropertyInfo property, Expression: { } receiver })
        {
            properties.Add(property);
            current = receiver;
        }

        while (current is UnaryExpression cast && IsCast(cast) && cast.Type.IsAssignableFrom(parameter.Type))
        {
            current = cast.Operand;
        }

        if (!ReferenceEquals(current, parameter) || properties.Count == 0)
        {
            return false;
        }

        properties[^1] = OwnProperty(properties[^1], parameter.Type);
        properties.Reverse();
        path = properties;
        return true;
    }

    /// <summary>
    /// A path written in a generic helper reads its first property from the interface the helper is constrained to,
    /// which may declare only a getter. When the destination implements it with a public property of its own, the path
    /// uses that one, whose setter the interface doesn't show. An explicit implementation keeps the interface's.
    /// </summary>
    private static PropertyInfo OwnProperty(PropertyInfo property, Type destinationType)
    {
        if (property.DeclaringType is not { IsInterface: true } contract
            || destinationType.IsInterface
            || property.GetMethod is not { } getter)
        {
            return property;
        }

        var map = destinationType.GetInterfaceMap(contract);
        var implementation = map.TargetMethods[Array.IndexOf(map.InterfaceMethods, getter)];

        return destinationType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(candidate => candidate.GetMethod is { } own
                && own.MetadataToken == implementation.MetadataToken
                && own.Module == implementation.Module
                && own.DeclaringType == implementation.DeclaringType)
            ?? property;
    }

    private static bool IsCast(UnaryExpression expression)
        => expression.NodeType is ExpressionType.Convert or ExpressionType.ConvertChecked or ExpressionType.TypeAs;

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
