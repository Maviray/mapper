namespace Maviray.Mapper;

/// <summary>
/// The context handed to context-aware resolvers during a map. Carries the per-call <see cref="Items"/>
/// supplied through <see cref="IMappingOperationOptions"/>. The same instance flows through the whole object graph of a single
/// <c>Map</c> call, including nested members and collection elements.
/// </summary>
public sealed class ResolutionContext
{
    internal ResolutionContext(IDictionary<string, object?> items)
    {
        Items = items;
    }

    /// <summary>
    /// The contextual values supplied for this map call (empty when none were provided). Values may be <c>null</c>.
    /// </summary>
    public IDictionary<string, object?> Items { get; }

    /// <summary>
    /// The current recursion depth of the in-progress map. The same context instance flows through the
    /// whole object graph of a single <c>Map</c> call, so this counter is the nesting level; the mapper
    /// uses it to fail loudly on a reference cycle instead of overflowing the stack.
    /// </summary>
    internal int Depth { get; set; }
}
