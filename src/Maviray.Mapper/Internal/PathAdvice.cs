using System.Reflection;

namespace Maviray.Mapper.Internal;

/// <summary>
/// The fix a <c>ForPath</c> error names when a member on the path has to be mapped as a whole.
/// </summary>
internal static class PathAdvice
{
    /// <summary>
    /// Says how to map the member at <paramref name="index"/> on <paramref name="path"/>: with <c>ForMember</c> for a
    /// member of the destination, and with <c>ForPath</c> and its dotted path, such as <c>Shipping.Address</c>, for a
    /// nested one, which <c>ForMember</c> rejects.
    /// </summary>
    public static string MapInstead(IReadOnlyList<PropertyInfo> path, int index, string typeName) => index == 0
        ? $"Map {path[0].Name} with ForMember and a map for {typeName} instead."
        : $"Map {string.Join('.', path.Take(index + 1).Select(property => property.Name))} with ForPath and a map for " +
          $"{typeName} instead.";

    /// <summary>
    /// Finds the outermost struct of the run of structs that ends at <paramref name="index"/>. Every struct in the run is
    /// reached as a copy of the one before it, so only the outermost, which a class object or the destination holds, can
    /// be mapped.
    /// </summary>
    public static int OutermostStruct(IReadOnlyList<PropertyInfo> path, int index)
    {
        while (index > 0 && path[index - 1].PropertyType.IsValueType)
        {
            index--;
        }

        return index;
    }
}
