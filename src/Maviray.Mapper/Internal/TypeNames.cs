using System.Globalization;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Writes a type for a message as C# writes it, where <c>Type.Name</c> would write <c>Nullable`1</c> (CP-07).
/// </summary>
internal static class TypeNames
{
    /// <summary>
    /// Writes <c>Env?</c> for <c>Nullable&lt;Env&gt;</c>, <c>Wrapper&lt;Box&gt;</c> for a generic type and <c>Box[]</c>
    /// for an array, writing each part by the same rule, and <c>Type.Name</c> for any other type, including a
    /// generic type whose name has no backtick.
    /// </summary>
    public static string Of(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return Of(underlying) + "?";
        }

        if (type.IsArray)
        {
            return $"{Of(type.GetElementType()!)}[{new string(',', type.GetArrayRank() - 1)}]";
        }

        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);

        if (!type.IsGenericType || tick < 0)
        {
            return name;
        }

        // A type nested in a generic type also carries its outer type's arguments: its own are the last ones.
        var arity = int.Parse(name.AsSpan(tick + 1), CultureInfo.InvariantCulture);
        var arguments = type.GetGenericArguments()[^arity..];
        return $"{name[..tick]}<{string.Join(", ", arguments.Select(Of))}>";
    }
}
