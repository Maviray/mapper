namespace Maviray.Mapper;

/// <summary>
/// Per-call mapping options.
/// Use <see cref="Items"/> to pass contextual values into a single <c>Map</c> call; member resolvers
/// configured with a <see cref="ResolutionContext"/> overload can then read them back.
/// </summary>
public interface IMappingOperationOptions
{
    /// <summary>
    /// A free-form bag of contextual values scoped to a single <c>Map</c> call, e.g.
    /// <c>opts =&gt; opts.Items["requiredScope"] = scope</c>. Values may be <c>null</c>.
    /// </summary>
    IDictionary<string, object?> Items { get; }
}
