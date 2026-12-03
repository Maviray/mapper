using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Maps enumerable source values into the destination's collection shape (array, <see cref="List{T}"/>,
/// or any of the common collection interfaces / concrete <see cref="ICollection{T}"/> implementations),
/// mapping each element through the owning <see cref="ObjectMapper"/>.
/// </summary>
internal static class CollectionMapper
{
    public static bool IsCollection(Type type)
        => type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(type);

    public static object Map(
        ObjectMapper mapper,
        object source,
        Type destinationType,
        object? destination,
        ResolutionContext context)
    {
        var elementType = GetElementType(destinationType);

        var listType = typeof(List<>).MakeGenericType(elementType);
        var list = (IList)UnwrappedReflection.CreateInstance(listType)!;

        foreach (var item in (IEnumerable)source)
        {
            list.Add(mapper.MapCore(item, null, elementType, null, context));
        }

        if (TryFill(destination, elementType, list))
        {
            return destination;
        }

        if (destinationType.IsArray)
        {
            var array = Array.CreateInstance(elementType, list.Count);
            list.CopyTo(array, 0);
            return array;
        }

        // List<T> and the common read-only / mutable collection interfaces are satisfied by List<T>.
        if (destinationType.IsAssignableFrom(listType))
        {
            return list;
        }

        // A concrete ICollection<T> with a parameterless constructor (e.g. HashSet<T>, Collection<T>).
        var concrete = TryCreateConcreteCollection(destinationType, elementType, list);
        if (concrete != null)
        {
            return concrete;
        }

        // Fall back to the List<T> we already built.
        return list;
    }

    /// <summary>
    /// Clears <paramref name="destination"/> and adds <paramref name="items"/> to it, when it is an
    /// <see cref="ICollection{T}"/> of <paramref name="elementType"/> that can change: not an array and not
    /// read-only. Returns whether it did; otherwise the caller builds a new collection.
    /// </summary>
    private static bool TryFill([NotNullWhen(true)] object? destination, Type elementType, IList items)
    {
        if (destination == null || destination is Array)
        {
            return false;
        }

        var collectionType = typeof(ICollection<>).MakeGenericType(elementType);

        if (!collectionType.IsInstanceOfType(destination)
            || (bool)UnwrappedReflection.GetValue(
                collectionType.GetProperty(nameof(ICollection<object>.IsReadOnly))!, destination)!)
        {
            return false;
        }

        UnwrappedReflection.Invoke(collectionType.GetMethod(nameof(ICollection<object>.Clear))!, destination);

        var add = collectionType.GetMethod(nameof(ICollection<object>.Add))!;
        foreach (var item in items)
        {
            UnwrappedReflection.Invoke(add, destination, item);
        }

        return true;
    }

    private static object? TryCreateConcreteCollection(Type destinationType, Type elementType, IList items)
    {
        if (destinationType.IsInterface || destinationType.IsAbstract)
        {
            return null;
        }

        if (destinationType.GetConstructor(Type.EmptyTypes) == null)
        {
            return null;
        }

        var collectionInterface = typeof(ICollection<>).MakeGenericType(elementType);
        if (!collectionInterface.IsAssignableFrom(destinationType))
        {
            return null;
        }

        // A concrete type with a public parameterless constructor, checked above, so never null.
        var instance = UnwrappedReflection.CreateInstance(destinationType)!;
        var add = collectionInterface.GetMethod(nameof(ICollection<object>.Add))!;
        var addArgs = new object[1];

        foreach (var item in items)
        {
            addArgs[0] = item;
            UnwrappedReflection.Invoke(add, instance, addArgs);
        }

        return instance;
    }

    private static Type GetElementType(Type collectionType)
    {
        if (collectionType.IsArray)
        {
            return collectionType.GetElementType()!;
        }

        if (collectionType.IsGenericType && collectionType.GetGenericTypeDefinition() == typeof(IEnumerable<>))
        {
            return collectionType.GetGenericArguments()[0];
        }

        var enumerableInterface = collectionType
            .GetInterfaces()
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));

        return enumerableInterface?.GetGenericArguments()[0] ?? typeof(object);
    }
}
