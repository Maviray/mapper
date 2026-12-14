namespace Maviray.Mapper;

/// <summary>
/// Thrown when <see cref="IObjectMapper"/> exceeds its maximum recursion depth while mapping an object
/// graph. This almost always means the graph contains a reference cycle (for example the bidirectional
/// entity relationships Entity Framework's relationship fixup fills in automatically). This mapper does
/// not support cyclic graphs, so it stops with this ordinary, catchable exception rather than recursing
/// until the stack overflows and the whole process is terminated. <see cref="MappingConfiguration.MaxDepth"/> sets
/// the limit, 10 by default; raise it, up to 256, for a graph that is legitimately deeper.
/// </summary>
public sealed class MappingRecursionException : InvalidOperationException
{
    internal MappingRecursionException(Type sourceType, Type destinationType, int maxDepth)
        : base(
            $"Mapping exceeded the maximum recursion depth of {maxDepth} while mapping '{sourceType}' to " +
            $"'{destinationType}'. The object graph most likely contains a reference cycle, which " +
            "this mapper can't map. " + HowToGoDeeper(maxDepth))
    {
        SourceType = sourceType;
        DestinationType = destinationType;
        MaxDepth = maxDepth;
    }

    /// <summary>The source type being mapped at the point the depth limit was reached.</summary>
    public Type SourceType { get; }

    /// <summary>The destination type being mapped at the point the depth limit was reached.</summary>
    public Type DestinationType { get; }

    /// <summary>The maximum recursion depth that was exceeded.</summary>
    public int MaxDepth { get; }

    // RF-01: at the ceiling, raising the limit isn't possible, so the message doesn't advise it.
    private static string HowToGoDeeper(int maxDepth)
        => maxDepth == MappingConfiguration.MAX_DEPTH_CEILING
            ? "If it has no cycle, it is deeper than the mapper allows: MappingConfiguration.MaxDepth is already at its " +
              $"highest value, {MappingConfiguration.MAX_DEPTH_CEILING}."
            : $"If it has no cycle, raise MappingConfiguration.MaxDepth (up to {MappingConfiguration.MAX_DEPTH_CEILING}).";
}
