namespace Maviray.Mapper.Internal;

/// <summary>
/// Default <see cref="IMappingOperationOptions"/> implementation, populated by the caller's
/// <c>configureOptions</c> delegate and then projected into a <see cref="ResolutionContext"/>.
/// </summary>
internal sealed class MappingOperationOptions : IMappingOperationOptions
{
    public IDictionary<string, object?> Items { get; } = new Dictionary<string, object?>();
}
