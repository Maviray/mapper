using System.Reflection;

namespace Maviray.Mapper.Internal;

/// <summary>
/// The mutable, non-generic representation of a single <c>CreateMap</c> declaration. Populated by the
/// fluent <see cref="MappingExpression{TSource,TDestination}"/> and later compiled into a
/// <see cref="TypeMap"/> by <see cref="MappingConfiguration"/>.
/// </summary>
internal sealed class TypeMapConfiguration
{
    public TypeMapConfiguration(Type sourceType, Type destinationType)
    {
        SourceType = sourceType;
        DestinationType = destinationType;
    }

    public Type SourceType { get; }

    public Type DestinationType { get; }

    /// <summary>Member overrides keyed by destination member name (case-insensitive).</summary>
    public Dictionary<string, MemberConfiguration> Members { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Constructor parameter overrides keyed by parameter name (case-insensitive).</summary>
    public Dictionary<string, CtorParamConfiguration> CtorParams { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Nested destination path mappings declared via <c>ForPath</c>.</summary>
    public List<PathConfiguration> Paths { get; } = new();

    /// <summary>Whole-pair converter supplied by <c>ConvertUsing</c> (boxed).</summary>
    public Func<object, object?>? CustomConverter { get; set; }

    /// <summary>Explicit destination factory supplied by <c>ConstructUsing</c> (boxed).</summary>
    public Func<object, object?>? CustomConstructor { get; set; }

    /// <summary>
    /// Whether the declaration configures nothing: no <c>ForMember</c>, <c>ForCtorParam</c> or <c>ForPath</c>, and
    /// no <c>ConvertUsing</c> or <c>ConstructUsing</c>.
    /// </summary>
    public bool ConfiguresNothing
        => Members.Count == 0
            && CtorParams.Count == 0
            && Paths.Count == 0
            && CustomConverter == null
            && CustomConstructor == null;

    public MemberConfiguration GetOrAddMember(string destinationMemberName)
    {
        if (!Members.TryGetValue(destinationMemberName, out var configuration))
        {
            configuration = new MemberConfiguration(destinationMemberName);
            Members[destinationMemberName] = configuration;
        }

        return configuration;
    }

    public CtorParamConfiguration GetOrAddCtorParam(string parameterName)
    {
        if (!CtorParams.TryGetValue(parameterName, out var configuration))
        {
            configuration = new CtorParamConfiguration(parameterName);
            CtorParams[parameterName] = configuration;
        }

        return configuration;
    }

    public PathConfiguration AddPath(IReadOnlyList<PropertyInfo> path, string expression)
    {
        var configuration = new PathConfiguration(path, expression);
        Paths.Add(configuration);
        return configuration;
    }
}
