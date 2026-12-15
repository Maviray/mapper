using System.Diagnostics.CodeAnalysis;

namespace Maviray.Mapper;

/// <summary>
/// Maps objects onto other objects according to a <see cref="MappingConfiguration"/>. Get one from
/// <see cref="MappingConfiguration.CreateMapper"/>.
/// </summary>
/// <remarks>
/// An exception thrown by your own code while an object is mapped reaches the caller as it was thrown. That code is a
/// constructor, a property getter or setter, a collection's <c>Add</c> or <c>Clear</c>, or a delegate such as a
/// <c>MapFrom</c> resolver. The mapper's own failures include a <see cref="MappingRecursionException"/> for a
/// reference cycle or a graph nested too deep, an <see cref="InsufficientExecutionStackException"/> when the stack runs
/// short before that, and an <see cref="InvalidOperationException"/> for a pair it can't map.
/// A value it can't convert fails with the runtime's exception for that conversion: for example a
/// <see cref="FormatException"/> for text that isn't a <see cref="Guid"/>, an <see cref="ArgumentException"/> for
/// text that names no member of an enum, or an <see cref="OverflowException"/> for a number too large for its
/// destination.
/// </remarks>
public interface IObjectMapper
{
    /// <summary>Maps <paramref name="source"/> to a new instance of <typeparamref name="TDestination"/>.</summary>
    /// <returns>
    /// The mapped object, or <c>default</c> (<c>null</c> for a reference type) when <paramref name="source"/> is <c>null</c>.
    /// </returns>
    [return: NotNullIfNotNull(nameof(source))]
    TDestination? Map<TDestination>(object? source);

    /// <summary>
    /// Maps <paramref name="source"/> to a new instance of <typeparamref name="TDestination"/>, passing
    /// contextual values to the map via <paramref name="configureOptions"/> (e.g.
    /// <c>opts =&gt; opts.Items["key"] = value</c>).
    /// </summary>
    /// <returns>
    /// The mapped object, or <c>default</c> (<c>null</c> for a reference type) when <paramref name="source"/> is <c>null</c>.
    /// </returns>
    [return: NotNullIfNotNull(nameof(source))]
    TDestination? Map<TDestination>(object? source, Action<IMappingOperationOptions> configureOptions);

    /// <summary>Maps <paramref name="source"/> to a new instance of <typeparamref name="TDestination"/>.</summary>
    /// <returns>
    /// The mapped object, or <c>default</c> (<c>null</c> for a reference type) when <paramref name="source"/> is <c>null</c>.
    /// </returns>
    [return: NotNullIfNotNull(nameof(source))]
    TDestination? Map<TSource, TDestination>(TSource source);

    /// <summary>
    /// Maps <paramref name="source"/> to a new instance of <typeparamref name="TDestination"/>, passing
    /// contextual values to the map via <paramref name="configureOptions"/>.
    /// </summary>
    /// <returns>
    /// The mapped object, or <c>default</c> (<c>null</c> for a reference type) when <paramref name="source"/> is <c>null</c>.
    /// </returns>
    [return: NotNullIfNotNull(nameof(source))]
    TDestination? Map<TSource, TDestination>(TSource source, Action<IMappingOperationOptions> configureOptions);

    /// <summary>Maps <paramref name="source"/> onto the existing <paramref name="destination"/> instance and returns it.</summary>
    /// <returns>
    /// <paramref name="destination"/>, mapped, or unchanged when <paramref name="source"/> is <c>null</c>. For a
    /// collection that can't change, or a pair configured with <c>ConvertUsing</c>, a new object (see the remarks).
    /// </returns>
    /// <remarks>
    /// A <paramref name="destination"/> that is an <see cref="ICollection{T}"/> of the destination's element type, and
    /// neither an array nor read-only, is cleared, filled with the mapped elements and returned. An array or a read-only
    /// collection is left as it is, and a new collection is returned instead. A pair configured with <c>ConvertUsing</c>
    /// returns the converter's result and leaves <paramref name="destination"/> as it was. Every element is mapped
    /// before an existing collection is cleared, so when an element fails to map, <paramref name="destination"/> is
    /// left as it was. When the collection's own <c>Add</c> throws, it is left cleared and partly filled.
    /// <para>
    /// The constructor of an existing object doesn't run, so the members its constructor would set are written through
    /// their setters, with the value the constructor would get. A member that must keep its value, such as an
    /// <c>Id</c>, needs <c>Ignore</c>. <c>Ignore</c> also passes the parameter's default when the same map creates an
    /// object, so map updates from a source type of their own and ignore the member there. A get-only member is left
    /// as it is, and so is a member whose type can't hold
    /// the parameter's, such as an <c>EmailAddress</c> the constructor builds from a <c>string</c>.
    /// </para>
    /// </remarks>
    [return: NotNullIfNotNull(nameof(source))]
    [return: NotNullIfNotNull(nameof(destination))]
    TDestination? Map<TSource, TDestination>(TSource source, TDestination destination);

    /// <summary>
    /// Maps <paramref name="source"/> onto the existing <paramref name="destination"/> instance and returns it,
    /// passing contextual values to the map via <paramref name="configureOptions"/>.
    /// </summary>
    /// <returns>
    /// <paramref name="destination"/>, mapped, or unchanged when <paramref name="source"/> is <c>null</c>. For a
    /// collection that can't change, or a pair configured with <c>ConvertUsing</c>, a new object (see the remarks).
    /// </returns>
    /// <remarks>
    /// A <paramref name="destination"/> that is an <see cref="ICollection{T}"/> of the destination's element type, and
    /// neither an array nor read-only, is cleared, filled with the mapped elements and returned. An array or a read-only
    /// collection is left as it is, and a new collection is returned instead. A pair configured with <c>ConvertUsing</c>
    /// returns the converter's result and leaves <paramref name="destination"/> as it was. Every element is mapped
    /// before an existing collection is cleared, so when an element fails to map, <paramref name="destination"/> is
    /// left as it was. When the collection's own <c>Add</c> throws, it is left cleared and partly filled.
    /// <para>
    /// The constructor of an existing object doesn't run, so the members its constructor would set are written through
    /// their setters, with the value the constructor would get. A member that must keep its value, such as an
    /// <c>Id</c>, needs <c>Ignore</c>. <c>Ignore</c> also passes the parameter's default when the same map creates an
    /// object, so map updates from a source type of their own and ignore the member there. A get-only member is left
    /// as it is, and so is a member whose type can't hold
    /// the parameter's, such as an <c>EmailAddress</c> the constructor builds from a <c>string</c>.
    /// </para>
    /// </remarks>
    [return: NotNullIfNotNull(nameof(source))]
    [return: NotNullIfNotNull(nameof(destination))]
    TDestination? Map<TSource, TDestination>(
        TSource source,
        TDestination destination,
        Action<IMappingOperationOptions> configureOptions);

    /// <summary>Non-generic map, primarily for scenarios where the types are only known at runtime.</summary>
    /// <returns>The mapped object, or <c>null</c> when <paramref name="source"/> is <c>null</c>.</returns>
    [return: NotNullIfNotNull(nameof(source))]
    object? Map(object? source, Type sourceType, Type destinationType);
}
