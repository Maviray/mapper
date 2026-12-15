using System.Reflection;

namespace Maviray.Mapper.Internal;

/// <summary>
/// The compiled, immutable plan for mapping one source type to one destination type. Built by
/// <see cref="MappingConfiguration"/> from a <see cref="TypeMapConfiguration"/> and executed by
/// <see cref="ObjectMapper"/>.
/// </summary>
internal sealed class TypeMap
{
    public TypeMap(Type sourceType, Type destinationType)
    {
        SourceType = sourceType;
        DestinationType = destinationType;
    }

    public Type SourceType { get; }

    public Type DestinationType { get; }

    public IReadOnlyList<PropertyMap> PropertyMaps { get; set; } = Array.Empty<PropertyMap>();

    /// <summary>Nested destination path instructions declared via <c>ForPath</c>.</summary>
    public IReadOnlyList<PathMap> PathMaps { get; set; } = Array.Empty<PathMap>();

    /// <summary>When set, the whole pair is converted by this delegate and property maps are ignored.</summary>
    public Func<object, object?>? CustomConverter { get; set; }

    /// <summary>Explicit destination factory (<c>ConstructUsing</c>); takes precedence over <see cref="Constructor"/>.</summary>
    public Func<object, object?>? CustomConstructor { get; set; }

    /// <summary>The constructor to invoke when the destination has no parameterless constructor.</summary>
    public ConstructorInfo? Constructor { get; set; }

    /// <summary>
    /// The members that match a parameter of <see cref="Constructor"/> and have a setter, with the value the constructor
    /// would get. Applied only when mapping onto an existing object, whose constructor doesn't run (CP-14).
    /// </summary>
    public IReadOnlyList<PropertyMap> ConstructorMemberMaps { get; set; } = Array.Empty<PropertyMap>();

    /// <summary>Parameter maps aligned with <see cref="Constructor"/>'s parameters.</summary>
    public IReadOnlyList<ConstructorParameterMap> ConstructorParameterMaps { get; set; } =
        Array.Empty<ConstructorParameterMap>();

    /// <summary>Destination properties that have no resolver and no convention match (used by validation).</summary>
    public IReadOnlyList<string> UnmappedDestinationMembers { get; set; } = Array.Empty<string>();

    /// <summary>Names passed to <c>ForCtorParam</c> that match no parameter of the mapped constructor (used by validation).</summary>
    public IReadOnlyList<string> UnmatchedConstructorParameters { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Members configured with <c>ForMember</c>, and not ignored, that the map neither sets through a property setter nor
    /// passes to its constructor (used by validation).
    /// </summary>
    public IReadOnlyList<string> UnsettableMembers { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Members configured with <c>ForMember</c> whose constructor parameter a <c>ForCtorParam</c> also configures, on the
    /// constructor the map uses (used by validation, CP-03).
    /// </summary>
    public IReadOnlyList<string> MembersAlsoConfiguredByForCtorParam { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Parameters of the constructor the map uses that get no value, as declared (used by validation, CP-04).
    /// </summary>
    public IReadOnlyList<string> ConstructorParametersWithoutValue { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Members with a setter and a <c>ForMember</c> that isn't ignored, such as a <c>Condition</c> alone, that get no value:
    /// no <c>MapFrom</c> and no source member of the same name. Also such members that the constructor sets and a
    /// <c>ForPath</c> fills, with no <c>ForCtorParam</c> (used by validation, CP-09).
    /// </summary>
    public IReadOnlyList<string> MembersGivingNoValue { get; set; } = Array.Empty<string>();
}
