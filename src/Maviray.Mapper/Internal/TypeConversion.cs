using System.Globalization;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Handles conversion of "primitive-like" values: assignable references, <see cref="Nullable{T}"/>,
/// enums, <see cref="Guid"/>, strings and any <see cref="IConvertible"/> pair. Complex object graphs
/// and collections are handled elsewhere (see <see cref="ObjectMapper"/> / <see cref="CollectionMapper"/>).
/// </summary>
internal static class TypeConversion
{
    /// <summary>
    /// Returns <c>true</c> for types the mapper treats as a single scalar value rather than an
    /// object graph to be recursed into.
    /// </summary>
    public static bool IsScalar(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;

        return underlying.IsPrimitive
            || underlying.IsEnum
            || underlying == typeof(string)
            || underlying == typeof(decimal)
            || underlying == typeof(DateTime)
            || underlying == typeof(DateTimeOffset)
            || underlying == typeof(TimeSpan)
            || underlying == typeof(Guid);
    }

    /// <summary>
    /// Attempts to convert <paramref name="value"/> to <paramref name="destinationType"/> using the
    /// scalar conversion rules. Returns <c>false</c> when no scalar conversion applies (the caller
    /// should then treat the value as a complex graph).
    /// </summary>
    public static bool TryConvert(object? value, Type destinationType, out object? result)
    {
        result = null;

        if (value == null)
        {
            return true;
        }

        var underlying = Nullable.GetUnderlyingType(destinationType) ?? destinationType;
        var sourceType = value.GetType();

        if (underlying.IsAssignableFrom(sourceType))
        {
            result = value;
            return true;
        }

        if (underlying.IsEnum)
        {
            result = value is string enumText
                ? Enum.Parse(underlying, enumText, ignoreCase: true)
                : Enum.ToObject(underlying, value);
            return true;
        }

        if (underlying == typeof(Guid))
        {
            result = value switch
            {
                Guid guid => guid,
                string text => Guid.Parse(text),
                _ => throw new InvalidCastException($"Cannot convert '{sourceType}' to Guid."),
            };
            return true;
        }

        if (underlying == typeof(string))
        {
            if (!sourceType.IsEnum && value is not (IConvertible or Guid))
            {
                return false;
            }

            result = Convert.ToString(value, CultureInfo.InvariantCulture);
            return true;

        }

        if (value is not IConvertible || !typeof(IConvertible).IsAssignableFrom(underlying))
        {
            return false;
        }

        result = Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
        return true;

    }
}
