using System.Reflection;

namespace Maviray.Mapper.Internal;

/// <summary>
/// A compiled instruction for populating a nested destination member reached through a chain of
/// properties (e.g. <c>dest.Destination.Value</c>), creating the intermediate objects on demand.
/// </summary>
internal sealed class PathMap
{
    public PathMap(
        IReadOnlyList<PropertyInfo> path,
        string expression,
        Func<object, ResolutionContext, object?> sourceValueResolver,
        Func<object, bool>? condition)
    {
        Path = path;
        Expression = expression;
        SourceValueResolver = sourceValueResolver;
        Condition = condition;
    }

    /// <summary>The destination property chain, in declaration order; the last entry is the leaf to set.</summary>
    public IReadOnlyList<PropertyInfo> Path { get; }

    /// <summary>The <c>ForPath</c> lambda's text, such as <c>d =&gt; d.Shipping.City</c>, for error messages.</summary>
    public string Expression { get; }

    /// <summary>Resolves the raw leaf value (boxed) for this path from the source and context.</summary>
    public Func<object, ResolutionContext, object?> SourceValueResolver { get; }

    /// <summary>Optional guard; when present and it returns <c>false</c> the path is left untouched.</summary>
    public Func<object, bool>? Condition { get; }
}
