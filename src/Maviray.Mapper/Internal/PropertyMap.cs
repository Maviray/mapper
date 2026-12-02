using System.Reflection;

namespace Maviray.Mapper.Internal;

/// <summary>
/// A compiled instruction for populating a single destination property.
/// </summary>
internal sealed class PropertyMap
{
    public PropertyMap(
        PropertyInfo destination,
        Func<object, ResolutionContext, object?> sourceValueResolver,
        Func<object, bool>? condition)
    {
        Destination = destination;
        SourceValueResolver = sourceValueResolver;
        Condition = condition;
    }

    public PropertyInfo Destination { get; }

    /// <summary>Resolves the raw source value (boxed) for this member from the source object and context.</summary>
    public Func<object, ResolutionContext, object?> SourceValueResolver { get; }

    /// <summary>Optional guard; when present and it returns <c>false</c> the member is left untouched.</summary>
    public Func<object, bool>? Condition { get; }
}
