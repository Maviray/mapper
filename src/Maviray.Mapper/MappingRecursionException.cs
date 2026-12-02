namespace Maviray.Mapper;

/// <summary>
/// Thrown when <see cref="IObjectMapper"/> exceeds its maximum recursion depth while mapping an object
/// graph. This almost always means the graph contains a reference cycle (for example the bidirectional
/// entity relationships Entity Framework's relationship fixup fills in automatically). This mapper does
/// not support cyclic graphs, so it stops with this ordinary, catchable exception rather than recursing
/// until the stack overflows and the whole process is terminated.
/// </summary>
public sealed class MappingRecursionException : InvalidOperationException
{
    internal MappingRecursionException(Type sourceType, Type destinationType, int maxDepth)
        : base(
            $"Mapping exceeded the maximum recursion depth of {maxDepth} while mapping '{sourceType}' to " +
            $"'{destinationType}'. The object graph most likely contains a reference cycle, which " +
            "this mapper cannot map cyclic graphs.")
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
}
