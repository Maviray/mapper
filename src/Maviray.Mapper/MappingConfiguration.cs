using System.Reflection;
using Maviray.Mapper.Internal;

namespace Maviray.Mapper;

/// <summary>
/// Collects <see cref="MappingProfile"/>s, compiles their declarations into the executable map registry
/// and produces an <see cref="IObjectMapper"/>.
/// </summary>
public sealed class MappingConfiguration
{
    /// <summary>The nesting limit a configuration starts with (NL-01).</summary>
    internal const int DEFAULT_MAX_DEPTH = 10;

    /// <summary>The lowest nesting limit allowed (NL-01).</summary>
    internal const int MAX_DEPTH_FLOOR = 1;

    /// <summary>The highest nesting limit allowed (NL-01).</summary>
    internal const int MAX_DEPTH_CEILING = 256;

    private readonly List<TypeMap> _maps;

    private int _maxDepth = DEFAULT_MAX_DEPTH;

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

    /// <summary>
    /// How many levels of nested objects a mapper maps before it stops with a <see cref="MappingRecursionException"/>.
    /// The default is 10, and the value must be between 1 and 256.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The limit guards against a reference cycle: without it, a cycle would recurse until the stack overflows, which
    /// ends the process. Raise it for a graph that is legitimately deep, such as a category tree. A collection doesn't
    /// count as a level; the objects inside it do, and so does each entry of a dictionary.
    /// </para>
    /// <para>
    /// The ceiling of 256 keeps a margin on a 1 MB thread stack for a tree whose levels pass through a list. A graph
    /// that needs more stack than that, for example one with nested collections at every level, stops with an
    /// <see cref="InsufficientExecutionStackException"/> when the stack runs short, never with a stack overflow.
    /// </para>
    /// <para>
    /// <see cref="CreateMapper"/> reads the value, so a mapper keeps the limit it was created with.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than 1 or greater than 256.</exception>
    public int MaxDepth
    {
        get => _maxDepth;
        set
        {
            if (value is < MAX_DEPTH_FLOOR or > MAX_DEPTH_CEILING)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value), value, $"MaxDepth must be between {MAX_DEPTH_FLOOR} and {MAX_DEPTH_CEILING}.");
            }

            _maxDepth = value;
        }
    }

    /// <summary>Creates the runtime mapper for this configuration, with the current <see cref="MaxDepth"/>.</summary>
    public IObjectMapper CreateMapper()
        => new ObjectMapper(_maps, _maxDepth);

    /// <summary>
    /// Throws if any configured destination member is neither mapped (by convention or <c>MapFrom</c>),
    /// ignored, nor supplied via a constructor, if a <c>ForCtorParam</c> names a parameter the mapped
    /// constructor does not have, or if a <c>ForMember</c> that isn't ignored names a member the map can't set: one
    /// with neither a setter the mapper sees nor a constructor parameter, such as a get-only property or a field.
    /// It also throws if a <c>ForMember</c> and a <c>ForCtorParam</c> both configure one member of the constructor the map
    /// uses, or if a parameter of that constructor gets no value: no <c>ForCtorParam</c>, no <c>ForMember</c> with
    /// <c>MapFrom</c> or <c>Ignore</c>, no <c>ForPath</c> that fills its member, no source member of the same name and no
    /// declared default. Last, it throws if a <c>ForMember</c> that isn't ignored and has no <c>MapFrom</c>, such as a
    /// <c>Condition</c> alone, gives no value: its member has a setter, or the constructor sets it and a <c>ForPath</c>
    /// fills it, and the source has no member of the same name.
    /// Each kind is listed in this order, map by map. Pairs using <c>ConvertUsing</c> are exempt from these checks.
    /// </summary>
    public void AssertConfigurationIsValid()
    {
        var unmappedErrors = _maps
            .Where(map => map.CustomConverter == null && map.UnmappedDestinationMembers.Count > 0)
            .Select(map =>
                Line(map, "unmapped destination members", map.UnmappedDestinationMembers));

        var ctorParamErrors = _maps
            .Where(map => map.UnmatchedConstructorParameters.Count > 0)
            .Select(map =>
                Line(map, "ForCtorParam names no constructor parameter", map.UnmatchedConstructorParameters));

        var unsettableErrors = _maps
            .Where(map => map.UnsettableMembers.Count > 0)
            .Select(map =>
                Line(map, "ForMember names members the map can't set", map.UnsettableMembers));

        var doublyConfiguredErrors = _maps
            .Where(map => map.MembersAlsoConfiguredByForCtorParam.Count > 0)
            .Select(map =>
                Line(map, "ForMember and ForCtorParam both configure", map.MembersAlsoConfiguredByForCtorParam));

        var noValueErrors = _maps
            .Where(map => map.ConstructorParametersWithoutValue.Count > 0)
            .Select(map =>
                Line(map, "constructor parameters with no value", map.ConstructorParametersWithoutValue));

        var givingNoValueErrors = _maps
            .Where(map => map.MembersGivingNoValue.Count > 0)
            .Select(map =>
                Line(map, "ForMember gives no value for", map.MembersGivingNoValue));

        // CP-11: grouped by kind, then by map.
        var errors = unmappedErrors
            .Concat(ctorParamErrors)
            .Concat(unsettableErrors)
            .Concat(doublyConfiguredErrors)
            .Concat(noValueErrors)
            .Concat(givingNoValueErrors)
            .ToList();

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                "Mapping configuration is invalid:" + Environment.NewLine + string.Join(Environment.NewLine, errors));
        }
    }

    // Every line starts with the pair, written as C# writes its types (CP-07).
    private static string Line(TypeMap map, string kind, IEnumerable<string> names)
        => $"{TypeNames.Of(map.SourceType)} -> {TypeNames.Of(map.DestinationType)}: {kind} [{string.Join(", ", names)}]";

    // FU-01: a map to T? (a struct that isn't a collection) that configures nothing is left out, so T? maps as T.
    private static bool IsEmptyNullableStructMap(TypeMapConfiguration configuration)
        => configuration.ConfiguresNothing
            && Nullable.GetUnderlyingType(configuration.DestinationType) is { } underlyingType
            && !CollectionMapper.IsCollection(underlyingType);

    // Maviray.Mapper.DependencyInjection mirrors this rule through public reflection to tell "no profile" apart, and a
    // DI package can run with a later core, so treat a change here as a change to public behaviour.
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
