using System.Reflection;
using Maviray.Mapper.Internal;

namespace Maviray.Mapper;

/// <summary>
/// Collects <see cref="MappingProfile"/>s, compiles their declarations into the executable map registry
/// and produces an <see cref="IObjectMapper"/>.
/// </summary>
public sealed class MappingConfiguration
{
    private readonly List<TypeMap> _maps;

    /// <summary>Builds a configuration from the supplied profiles.</summary>
    public MappingConfiguration(params MappingProfile[] profiles)
        : this((IEnumerable<MappingProfile>)profiles)
    {
    }

    /// <summary>Builds a configuration from the supplied profiles.</summary>
    public MappingConfiguration(IEnumerable<MappingProfile> profiles)
    {
        _maps = (profiles ?? Enumerable.Empty<MappingProfile>())
            .Where(profile => profile != null)
            .SelectMany(profile => profile.TypeMaps)
            .Where(configuration => !IsEmptyNullableStructMap(configuration))
            .Select(TypeMapFactory.Compile)
            .ToList();
    }

    /// <summary>
    /// Scans the given assemblies for <see cref="MappingProfile"/> subclasses, instantiates them and builds the
    /// configuration. It skips abstract types, open generic types, types without a public parameterless constructor,
    /// and <c>null</c> assemblies. An exception thrown by a profile's constructor reaches the caller as it was thrown.
    /// </summary>
    public static MappingConfiguration FromAssemblies(params Assembly[] assemblies)
    {
        var profiles = (assemblies ?? Array.Empty<Assembly>())
            .Where(assembly => assembly != null)
            .SelectMany(GetLoadableTypes)
            .Where(IsProfileType)
            .Select(type => (MappingProfile)UnwrappedReflection.CreateInstance(type)!)
            .ToList();

        return new(profiles);
    }

    /// <summary>Builds a configuration from the supplied profiles.</summary>
    public static MappingConfiguration FromProfileCollection(IEnumerable<MappingProfile> profiles) => new(profiles);

    /// <summary>Creates the runtime mapper for this configuration.</summary>
    public IObjectMapper CreateMapper()
        => new ObjectMapper(_maps);

    /// <summary>
    /// Throws if any configured destination member is neither mapped (by convention or <c>MapFrom</c>),
    /// ignored, nor supplied via a constructor, or if a <c>ForCtorParam</c> names a parameter the mapped
    /// constructor does not have. Pairs using <c>ConvertUsing</c> are exempt from the member check.
    /// </summary>
    public void AssertConfigurationIsValid()
    {
        var unmappedErrors = _maps
            .Where(map => map.CustomConverter == null && map.UnmappedDestinationMembers.Count > 0)
            .Select(map =>
                $"{map.SourceType.Name} -> {map.DestinationType.Name}: unmapped destination members " +
                $"[{string.Join(", ", map.UnmappedDestinationMembers)}]");

        var ctorParamErrors = _maps
            .Where(map => map.UnmatchedConstructorParameters.Count > 0)
            .Select(map =>
                $"{map.SourceType.Name} -> {map.DestinationType.Name}: ForCtorParam names no constructor parameter " +
                $"[{string.Join(", ", map.UnmatchedConstructorParameters)}]");

        var errors = unmappedErrors.Concat(ctorParamErrors).ToList();

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                "Mapping configuration is invalid:" + Environment.NewLine + string.Join(Environment.NewLine, errors));
        }
    }

    // FU-01: a map to T? (a struct that isn't a collection) that configures nothing is left out, so T? maps as T.
    private static bool IsEmptyNullableStructMap(TypeMapConfiguration configuration)
        => configuration.ConfiguresNothing
            && Nullable.GetUnderlyingType(configuration.DestinationType) is { } underlyingType
            && !CollectionMapper.IsCollection(underlyingType);

    private static bool IsProfileType(Type type)
        => type != null
            && !type.IsAbstract
            && !type.ContainsGenericParameters
            && typeof(MappingProfile).IsAssignableFrom(type)
            && type.GetConstructor(Type.EmptyTypes) != null;

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.Where(type => type != null)!;
        }
    }
}
