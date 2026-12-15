using System.Reflection;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Compiles the mutable <see cref="TypeMapConfiguration"/> (or a pure convention pair) into an
/// executable <see cref="TypeMap"/>: resolving per-member value resolvers, constructor parameter
/// maps and the set of unmapped destination members.
/// </summary>
internal static class TypeMapFactory
{
    /// <summary>Builds a convention-only map (used for nested types that were never explicitly configured).</summary>
    public static TypeMap BuildConventionMap(Type sourceType, Type destinationType)
        => Compile(new TypeMapConfiguration(sourceType, destinationType));

    public static TypeMap Compile(TypeMapConfiguration configuration)
    {
        var map = new TypeMap(configuration.SourceType, configuration.DestinationType);

        if (configuration.CustomConverter != null)
        {
            map.CustomConverter = configuration.CustomConverter;
            return map;
        }

        var sourceProperties = ReflectionHelper
            .GetMappableProperties(configuration.SourceType)
            .Where(p => p.CanRead)
            .ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

        map.CustomConstructor = configuration.CustomConstructor;

        var constructorParameterNames = ResolveConstructor(configuration, sourceProperties, map);

        var pathMaps = BuildPathMaps(configuration);
        var pathRootNames = new HashSet<string>(
            pathMaps.Select(pathMap => pathMap.Path[0].Name),
            StringComparer.OrdinalIgnoreCase);

        var propertyMaps = new List<PropertyMap>();
        var unmapped = new List<string>();
        var givingNoValue = new List<string>();

        foreach (var destination in ReflectionHelper.GetMappableProperties(configuration.DestinationType))
        {
            configuration.Members.TryGetValue(destination.Name, out var member);

            // A member backed by a constructor parameter is populated during construction; don't also
            // assign it through a property setter (that would redundantly re-set it, or clobber a
            // ForCtorParam override with the convention-based value).
            if (constructorParameterNames.Contains(destination.Name))
            {
                // CP-09: without MapFrom the parameter gets no value whatever a Condition says, and a ForPath then
                // fills the member. Without a ForPath, CP-04 reports the parameter instead.
                if (member is { Ignored: false, ValueResolver: null }
                    && pathRootNames.Contains(destination.Name)
                    && !configuration.CtorParams.ContainsKey(destination.Name)
                    && !sourceProperties.ContainsKey(destination.Name))
                {
                    givingNoValue.Add(destination.Name);
                }

                continue;
            }

            if (!destination.CanWrite || member is { Ignored: true })
            {
                continue;
            }

            var resolver = ResolveSourceValue(member, sourceProperties, destination.Name);

            if (resolver == null)
            {
                // CP-09: a ForMember without MapFrom, such as a Condition alone, gives no value. Otherwise a member
                // whose nested path is populated via ForPath is not "unmapped".
                if (member != null)
                {
                    givingNoValue.Add(destination.Name);
                }
                else if (!pathRootNames.Contains(destination.Name))
                {
                    unmapped.Add(destination.Name);
                }

                continue;
            }

            propertyMaps.Add(new PropertyMap(destination, resolver, member?.Condition));
        }

        // SD-03: a ForMember the map applies neither through a setter nor through its constructor is dropped silently,
        // so it is reported. A member reported as one that gives no value isn't reported again.
        var applied = new HashSet<string>(
            propertyMaps.Select(propertyMap => propertyMap.Destination.Name)
                .Concat(constructorParameterNames)
                .Concat(givingNoValue),
            StringComparer.OrdinalIgnoreCase);

        map.PropertyMaps = propertyMaps;
        map.ConstructorMemberMaps = BuildConstructorMemberMaps(configuration, sourceProperties, map.Constructor);
        map.PathMaps = pathMaps;
        map.UnmappedDestinationMembers = unmapped;
        map.UnsettableMembers = configuration.Members.Values
            .Where(member => !member.Ignored && !applied.Contains(member.DestinationMemberName))
            .Select(member => member.DestinationMemberName)
            .ToList();
        map.UnmatchedConstructorParameters = configuration.CtorParams.Keys
            .Where(name => !constructorParameterNames.Contains(name))
            .ToList();
        map.MembersAlsoConfiguredByForCtorParam = configuration.Members.Keys
            .Where(name => constructorParameterNames.Contains(name) && configuration.CtorParams.ContainsKey(name))
            .ToList();
        map.ConstructorParametersWithoutValue = (map.Constructor?.GetParameters() ?? [])
            .Where(parameter => parameter.Name != null
                && !parameter.HasDefaultValue
                && !HasValue(configuration, sourceProperties, pathRootNames, parameter.Name))
            .Select(parameter => parameter.Name!)
            .ToList();
        map.MembersGivingNoValue = givingNoValue;
        return map;
    }

    /// <summary>
    /// CP-04: whether something gives a constructor parameter a value: a <c>ForCtorParam</c>, a <c>ForMember</c> with
    /// <c>MapFrom</c> or <c>Ignore</c>, a source member of the same name, or a <c>ForPath</c> that fills the member it
    /// matches. A <c>Condition</c> alone gives no value.
    /// </summary>
    private static bool HasValue(
        TypeMapConfiguration configuration,
        Dictionary<string, PropertyInfo> sourceProperties,
        HashSet<string> pathRootNames,
        string parameterName)
        => configuration.CtorParams.ContainsKey(parameterName)
            || (configuration.Members.TryGetValue(parameterName, out var member)
                && (member.Ignored || member.ValueResolver != null))
            || sourceProperties.ContainsKey(parameterName)
            || pathRootNames.Contains(parameterName);

    /// <summary>
    /// CP-14: for each parameter of the constructor the map uses, the member of the same name with a setter, given the
    /// value and condition the parameter gets. A parameter that gets no value, or only its declared default, adds nothing,
    /// so mapping onto an existing object leaves that member as it is. So does a member whose type can't hold the
    /// parameter's, such as an <c>EmailAddress</c> the constructor builds from a <c>string</c>: the constructor converts
    /// the value in a way the mapper can't repeat.
    /// </summary>
    private static List<PropertyMap> BuildConstructorMemberMaps(
        TypeMapConfiguration configuration,
        Dictionary<string, PropertyInfo> sourceProperties,
        ConstructorInfo? constructor)
    {
        var memberMaps = new List<PropertyMap>();

        if (constructor == null)
        {
            return memberMaps;
        }

        var settableMembers = ReflectionHelper
            .GetMappableProperties(configuration.DestinationType)
            .Where(property => property.CanWrite)
            .ToDictionary(property => property.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var parameter in constructor.GetParameters())
        {
            if (parameter.Name == null
                || !settableMembers.TryGetValue(parameter.Name, out var member)
                || !CanHold(member.PropertyType, parameter.ParameterType))
            {
                continue;
            }

            var (resolver, condition) = ResolveConstructorArgument(configuration, sourceProperties, parameter.Name);

            if (resolver != null)
            {
                memberMaps.Add(new PropertyMap(member, resolver, condition));
            }
        }

        return memberMaps;
    }

    /// <summary>Whether a member of <paramref name="memberType"/> can hold the value of a <paramref name="parameterType"/> parameter.</summary>
    private static bool CanHold(Type memberType, Type parameterType)
        => memberType.IsAssignableFrom(parameterType)
            || (Nullable.GetUnderlyingType(memberType) ?? memberType) == (Nullable.GetUnderlyingType(parameterType) ?? parameterType);

    /// <summary>Compiles the <c>ForPath</c> declarations that supply a value (non-ignored with a resolver).</summary>
    private static List<PathMap> BuildPathMaps(TypeMapConfiguration configuration)
        => configuration.Paths
            .Where(path => !path.Ignored && path.ValueResolver != null)
            .Select(path => new PathMap(path.Path, path.Expression, path.ValueResolver!, path.Condition))
            .ToList();

    /// <summary>
    /// Selects a constructor for destinations without a parameterless constructor and builds the
    /// parameter resolvers. Returns the set of parameter names so property-map validation can exclude them.
    /// </summary>
    private static HashSet<string> ResolveConstructor(
        TypeMapConfiguration configuration,
        IReadOnlyDictionary<string, PropertyInfo> sourceProperties,
        TypeMap map)
    {
        var parameterNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (configuration.CustomConstructor != null)
        {
            // ConstructUsing builds the instance itself, so any ForCtorParam overrides cannot apply;
            // they are reported as unmatched by the caller.
            return parameterNames;
        }

        // A parameterless constructor would normally be preferred, but an explicit ForCtorParam signals
        // intent to construct via a parameterised constructor, so honour it when one is configured.
        if (configuration.CtorParams.Count == 0 && configuration.DestinationType.GetConstructor(Type.EmptyTypes) != null)
        {
            return parameterNames;
        }

        var constructor = SelectConstructor(configuration, sourceProperties);

        if (constructor == null)
        {
            return parameterNames;
        }

        var parameterMaps = new List<ConstructorParameterMap>();

        foreach (var parameter in constructor.GetParameters())
        {
            if (parameter.Name == null)
            {
                continue;
            }

            var (resolver, condition) = ResolveConstructorArgument(configuration, sourceProperties, parameter.Name);
            parameterMaps.Add(new ConstructorParameterMap(
                parameter.ParameterType,
                resolver,
                condition,
                parameter.HasDefaultValue,
                parameter.HasDefaultValue ? parameter.DefaultValue : null));
            parameterNames.Add(parameter.Name);
        }

        map.Constructor = constructor;
        map.ConstructorParameterMaps = parameterMaps;
        return parameterNames;
    }

    /// <summary>
    /// Chooses the constructor to use for a destination without a parameterless constructor. Prefers a
    /// constructor whose every parameter can be satisfied (from a source member, a member override, or
    /// its own declared default); among those it prefers the most parameters. Falls back to the
    /// constructor with the most parameters when none are fully satisfiable.
    /// </summary>
    private static ConstructorInfo? SelectConstructor(
        TypeMapConfiguration configuration,
        IReadOnlyDictionary<string, PropertyInfo> sourceProperties)
        => configuration.DestinationType
            .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .Where(constructor => constructor.GetParameters().Length > 0)
            .OrderByDescending(constructor =>
                constructor.GetParameters().All(parameter => CanSatisfy(configuration, sourceProperties, parameter)))
            .ThenByDescending(constructor => constructor.GetParameters().Length)
            .FirstOrDefault();

    private static bool CanSatisfy(
        TypeMapConfiguration configuration,
        IReadOnlyDictionary<string, PropertyInfo> sourceProperties,
        ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue)
        {
            return true;
        }

        if (parameter.Name == null)
        {
            return false;
        }

        return ResolveCtorParamValue(configuration, sourceProperties, parameter.Name) != null;
    }

    /// <summary>
    /// Resolves what the map passes to a constructor parameter. A <c>ForCtorParam</c> wins, and a matching
    /// <c>ForMember</c> doesn't apply then (CP-03 reports the pair). Otherwise an ignored <c>ForMember</c> gives no
    /// resolver, so the parameter gets its default (CP-01), and any other gives its <c>MapFrom</c>, else the source member
    /// of the same name, with its <c>Condition</c> (CP-02).
    /// </summary>
    private static (Func<object, ResolutionContext, object?>? Resolver, Func<object, bool>? Condition) ResolveConstructorArgument(
        TypeMapConfiguration configuration,
        IReadOnlyDictionary<string, PropertyInfo> sourceProperties,
        string parameterName)
    {
        if (configuration.CtorParams.TryGetValue(parameterName, out var ctorParam) && ctorParam.ValueResolver != null)
        {
            return (ctorParam.ValueResolver, null);
        }

        configuration.Members.TryGetValue(parameterName, out var member);

        if (member is { Ignored: true })
        {
            return (null, null);
        }

        return (ResolveSourceValue(member, sourceProperties, parameterName), member?.Condition);
    }

    /// <summary>
    /// Resolves whether a constructor parameter can be filled, to choose the constructor. A <c>ForCtorParam</c> override
    /// wins; otherwise it falls back to a same-named <c>ForMember</c> override and then to a convention-based source
    /// property. It doesn't look at <c>Ignore</c>, so ignoring a member doesn't change the constructor chosen (CP-01).
    /// </summary>
    private static Func<object, ResolutionContext, object?>? ResolveCtorParamValue(
        TypeMapConfiguration configuration,
        IReadOnlyDictionary<string, PropertyInfo> sourceProperties,
        string parameterName)
    {
        if (configuration.CtorParams.TryGetValue(parameterName, out var ctorParam) && ctorParam.ValueResolver != null)
        {
            return ctorParam.ValueResolver;
        }

        configuration.Members.TryGetValue(parameterName, out var member);
        return ResolveSourceValue(member, sourceProperties, parameterName);
    }

    private static Func<object, ResolutionContext, object?>? ResolveSourceValue(
        MemberConfiguration? member,
        IReadOnlyDictionary<string, PropertyInfo> sourceProperties,
        string name)
    {
        if (member?.ValueResolver != null)
        {
            return member.ValueResolver;
        }

        if (sourceProperties.TryGetValue(name, out var sourceProperty))
        {
            return (source, _) => UnwrappedReflection.GetValue(sourceProperty, source);
        }

        return null;
    }
}
