using Maviray.Mapper.Internal;

namespace Maviray.Mapper;

/// <summary>
/// Base class for declaring a set of related maps. Derive from it and call <see cref="CreateMap{TSource,TDestination}"/> in the
/// constructor. Profiles are discovered from consumer assemblies at startup (see
/// <see cref="MappingConfiguration.FromAssemblies"/>).
/// </summary>
public abstract class MappingProfile
{
    private readonly List<TypeMapConfiguration> _typeMaps = new();

    internal IReadOnlyList<TypeMapConfiguration> TypeMaps => _typeMaps;

    /// <summary>
    /// Declares a map from <typeparamref name="TSource"/> to <typeparamref name="TDestination"/> and
    /// returns a fluent expression for further configuration.
    /// </summary>
    /// <remarks>
    /// A map to a nullable struct that isn't a collection, such as <c>CreateMap&lt;Point, PointDto?&gt;()</c>, that
    /// configures nothing has no effect: the source maps to <c>PointDto?</c> as it maps to <c>PointDto</c>, even when it
    /// has a member named <c>Value</c>. Configure the map to map the nullable struct its own way. For example,
    /// <c>ForCtorParam("value", p =&gt; p.MapFrom(s =&gt; s.Value))</c> fills it from the source's <c>Value</c>.
    /// </remarks>
    protected IMappingExpression<TSource, TDestination> CreateMap<TSource, TDestination>()
    {
        var configuration = new TypeMapConfiguration(typeof(TSource), typeof(TDestination));
        _typeMaps.Add(configuration);
        return new MappingExpression<TSource, TDestination>(configuration, _typeMaps);
    }
}
