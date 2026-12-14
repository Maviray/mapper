using System.Reflection;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Per-path configuration captured by <c>ForPath</c>. Holds the destination property chain plus boxed
/// delegates so the configuration model is non-generic and can be compiled uniformly into a
/// <see cref="PathMap"/>.
/// </summary>
internal sealed class PathConfiguration
{
    public PathConfiguration(IReadOnlyList<PropertyInfo> path, string expression)
    {
        Path = path;
        Expression = expression;
    }

    /// <summary>The destination property chain, in declaration order (e.g. <c>[Destination, Value]</c>).</summary>
    public IReadOnlyList<PropertyInfo> Path { get; }

    /// <summary>The <c>ForPath</c> lambda's text, such as <c>d =&gt; d.Shipping.City</c>, for error messages.</summary>
    public string Expression { get; }

    /// <summary>Custom value resolver supplied by <c>MapFrom</c>.</summary>
    public Func<object, ResolutionContext, object?>? ValueResolver { get; set; }

    /// <summary>Whether the path is excluded from mapping.</summary>
    public bool Ignored { get; set; }

    /// <summary>Optional predicate on the source; when it returns <c>false</c> the path is skipped.</summary>
    public Func<object, bool>? Condition { get; set; }
}
