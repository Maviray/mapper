namespace Maviray.Mapper;

/// <summary>
/// Maps objects onto other objects according to a <see cref="MappingConfiguration"/>. It is the type consumers resolve from DI.
/// </summary>
public interface IObjectMapper
{
    /// <summary>Maps <paramref name="source"/> to a new instance of <typeparamref name="TDestination"/>.</summary>
    TDestination Map<TDestination>(object source);

    /// <summary>
    /// Maps <paramref name="source"/> to a new instance of <typeparamref name="TDestination"/>, passing
    /// contextual values to the map via <paramref name="configureOptions"/> (e.g.
    /// <c>opts =&gt; opts.Items["key"] = value</c>).
    /// </summary>
    TDestination Map<TDestination>(object source, Action<IMappingOperationOptions> configureOptions);

    /// <summary>Maps <paramref name="source"/> to a new instance of <typeparamref name="TDestination"/>.</summary>
    TDestination Map<TSource, TDestination>(TSource source);

    /// <summary>
    /// Maps <paramref name="source"/> to a new instance of <typeparamref name="TDestination"/>, passing
    /// contextual values to the map via <paramref name="configureOptions"/>.
    /// </summary>
    TDestination Map<TSource, TDestination>(TSource source, Action<IMappingOperationOptions> configureOptions);

    /// <summary>Maps <paramref name="source"/> onto the existing <paramref name="destination"/> instance and returns it.</summary>
    TDestination Map<TSource, TDestination>(TSource source, TDestination destination);

    /// <summary>
    /// Maps <paramref name="source"/> onto the existing <paramref name="destination"/> instance and returns it,
    /// passing contextual values to the map via <paramref name="configureOptions"/>.
    /// </summary>
    TDestination Map<TSource, TDestination>(
        TSource source,
        TDestination destination,
        Action<IMappingOperationOptions> configureOptions);

    /// <summary>Non-generic map, primarily for scenarios where the types are only known at runtime.</summary>
    object Map(object source, Type sourceType, Type destinationType);
}
