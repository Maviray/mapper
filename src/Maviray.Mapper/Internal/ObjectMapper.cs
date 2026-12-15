using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Maviray.Mapper.Internal;

/// <summary>
/// The runtime mapper. Holds the compiled <see cref="TypeMap"/> registry and recursively maps object
/// graphs: scalars, nested complex objects and collections. Convention maps for types that were never
/// explicitly configured are built on demand and cached.
/// </summary>
internal sealed class ObjectMapper : IObjectMapper
{
    /// <summary>
    /// The maximum object-graph nesting mapped before the mapper concludes the graph contains a reference
    /// cycle. A .NET stack overflow cannot be caught and takes the whole process down, so recursion is
    /// bounded, and the stack check in <see cref="MapCore"/> backs the bound. It comes from
    /// <see cref="MappingConfiguration.MaxDepth"/>.
    /// </summary>
    private readonly int _maxDepth;

    private readonly ConcurrentDictionary<TypePair, TypeMap> _maps;

    public ObjectMapper(IEnumerable<TypeMap> maps, int maxDepth)
    {
        _maxDepth = maxDepth;
        _maps = new();
        foreach (var map in maps)
        {
            _maps[new TypePair(map.SourceType, map.DestinationType)] = map;
        }
    }

    public TDestination? Map<TDestination>(object? source)
        => Cast<TDestination>(MapCore(source, source?.GetType(), typeof(TDestination), null, BuildContext(null)));

    public TDestination? Map<TDestination>(object? source, Action<IMappingOperationOptions> configureOptions)
        => Cast<TDestination>(MapCore(source, source?.GetType(), typeof(TDestination), null, BuildContext(configureOptions)));

    public TDestination? Map<TSource, TDestination>(TSource source)
        => Cast<TDestination>(MapCore(source, typeof(TSource), typeof(TDestination), null, BuildContext(null)));

    public TDestination? Map<TSource, TDestination>(TSource source, Action<IMappingOperationOptions> configureOptions)
        => Cast<TDestination>(MapCore(source, typeof(TSource), typeof(TDestination), null, BuildContext(configureOptions)));

    public TDestination? Map<TSource, TDestination>(TSource source, TDestination destination)
        => Cast<TDestination>(MapCore(source, typeof(TSource), typeof(TDestination), destination, BuildContext(null)));

    public TDestination? Map<TSource, TDestination>(
        TSource source,
        TDestination destination,
        Action<IMappingOperationOptions> configureOptions)
        => Cast<TDestination>(MapCore(source, typeof(TSource), typeof(TDestination), destination, BuildContext(configureOptions)));

    public object? Map(object? source, Type sourceType, Type destinationType)
        => MapCore(source, sourceType, destinationType, null, BuildContext(null));

    private static ResolutionContext BuildContext(Action<IMappingOperationOptions>? configureOptions)
    {
        var options = new MappingOperationOptions();
        configureOptions?.Invoke(options);
        return new ResolutionContext(options.Items);
    }

    /// <summary>
    /// The recursive heart of the mapper. Resolves the best strategy: a registered map (looked up by
    /// declared type, then runtime type, then base types/interfaces), collection mapping, cloning a
    /// complex graph, or scalar conversion.
    /// </summary>
    internal object? MapCore(
        object? source,
        Type? declaredSourceType,
        Type destinationType,
        object? destination,
        ResolutionContext context)
    {
        // NL-05: every step of the mapper passes through here, so running short of stack throws a catchable
        // InsufficientExecutionStackException instead of a stack overflow, which would end the process. MaxDepth
        // can't guarantee that for every shape of graph, every stack size, or a converter that calls back into Map.
        RuntimeHelpers.EnsureSufficientExecutionStack();

        if (source == null)
        {
            return destination;
        }

        var runtimeSourceType = source.GetType();

        if (TryResolveMap(declaredSourceType, runtimeSourceType, destinationType, out var map))
        {
            return map.CustomConverter != null
                ? map.CustomConverter(source)
                : ApplyMap(source, map, destination, context);
        }

        // MP-15: with no map for the T? pair itself, a T? destination maps as T. The runtime boxes a T? that has a
        // value as a T, so the result needs no conversion back. A struct collection (such as ImmutableArray<T>) is
        // left out: the collection mapper can't build one, and as a T? it takes a source of its own type as before.
        if (Nullable.GetUnderlyingType(destinationType) is { } underlyingType
            && !CollectionMapper.IsCollection(underlyingType))
        {
            return MapCore(source, declaredSourceType, underlyingType, destination, context);
        }

        if (CollectionMapper.IsCollection(runtimeSourceType) && CollectionMapper.IsCollection(destinationType))
        {
            return CollectionMapper.Map(this, source, destinationType, destination, context);
        }

        // Map (clone) complex graphs via a convention map rather than aliasing by reference. This runs
        // before scalar conversion so that a nested object whose source and destination types are the
        // same/assignable is copied, not shared.
        if (IsComplex(destinationType) && IsComplex(runtimeSourceType) && IsInstantiable(destinationType))
        {
            var conventionMap = _maps.GetOrAdd(
                new TypePair(runtimeSourceType, destinationType),
                pair => TypeMapFactory.BuildConventionMap(pair.SourceType, pair.DestinationType));

            return ApplyMap(source, conventionMap, destination, context);
        }

        if (TypeConversion.TryConvert(source, destinationType, out var converted))
        {
            return converted;
        }

        throw new InvalidOperationException(
            $"No mapping configured or inferable from '{runtimeSourceType}' to '{destinationType}'.");
    }

    /// <summary>
    /// Resolves a registered map preferring the declared source type, then the runtime type, then the
    /// runtime type's base classes (most-derived first) and interfaces. This lets a map registered
    /// against a base type or interface (e.g. <c>CreateMap&lt;IDto, X&gt;()</c>) resolve for derived runtime types.
    /// </summary>
    private bool TryResolveMap(Type? declaredSourceType, Type runtimeSourceType, Type destinationType, [NotNullWhen(true)] out TypeMap? map)
    {
        if (declaredSourceType != null
            && declaredSourceType != typeof(object)
            && _maps.TryGetValue(new TypePair(declaredSourceType, destinationType), out map))
        {
            return true;
        }

        if (_maps.TryGetValue(new TypePair(runtimeSourceType, destinationType), out map))
        {
            return true;
        }

        for (var baseType = runtimeSourceType.BaseType;
             baseType != null && baseType != typeof(object);
             baseType = baseType.BaseType)
        {
            if (_maps.TryGetValue(new TypePair(baseType, destinationType), out map))
            {
                return true;
            }
        }

        foreach (var interfaceType in runtimeSourceType.GetInterfaces())
        {
            if (_maps.TryGetValue(new TypePair(interfaceType, destinationType), out map))
            {
                return true;
            }
        }

        return false;
    }

    private object? ApplyMap(object source, TypeMap map, object? destination, ResolutionContext context)
    {
        // ApplyMap is the single choke point for descending into a complex object, so bounding the graph
        // here counts object-nesting depth (not scalar leaves) and lets the guard name a meaningful pair.
        if (context.Depth >= _maxDepth)
        {
            // A reference cycle would otherwise recurse until the stack overflows and the process is
            // terminated (uncatchable); fail loudly with a catchable exception naming the pair.
            throw new MappingRecursionException(map.SourceType, map.DestinationType, _maxDepth);
        }

        context.Depth++;
        try
        {
            object? target;

            if (destination == null)
            {
                target = CreateDestination(source, map, context);
            }
            else
            {
                // CP-14: an existing object's constructor doesn't run, so the members it would set are written here.
                target = destination;
                ApplyProperties(map.ConstructorMemberMaps, source, target, context);
            }

            ApplyProperties(map.PropertyMaps, source, target, context);

            foreach (var pathMap in map.PathMaps)
            {
                ApplyPath(map, source, pathMap, target, context);
            }

            return target;
        }
        finally
        {
            context.Depth--;
        }
    }

    private void ApplyProperties(
        IReadOnlyList<PropertyMap> propertyMaps,
        object source,
        object? target,
        ResolutionContext context)
    {
        foreach (var propertyMap in propertyMaps)
        {
            if (propertyMap.Condition != null && !propertyMap.Condition(source))
            {
                continue;
            }

            var rawValue = propertyMap.SourceValueResolver(source, context);
            var propertyType = propertyMap.Destination.PropertyType;
            var value = MapCore(rawValue, null, propertyType, null, context);

            if (value == null && IsNonNullableValueType(propertyType))
            {
                // Cannot assign null to a non-nullable value type; leave the default in place.
                continue;
            }

            UnwrappedReflection.SetValue(propertyMap.Destination, target, value);
        }
    }

    /// <summary>
    /// Populates a nested destination member reached through a property chain, creating the intermediate
    /// objects on demand. The final value is mapped/converted to the leaf property type, mirroring the
    /// per-property behaviour of <see cref="ApplyMap"/>. A <c>null</c> intermediate that can't be created and kept
    /// throws, rather than dropping the value (SD-04). <c>ForPath</c> has already rejected a leaf without a setter and a
    /// struct that holds the leaf (SD-01, SD-02).
    /// </summary>
    private void ApplyPath(TypeMap map, object source, PathMap pathMap, object? target, ResolutionContext context)
    {
        if (pathMap.Condition != null && !pathMap.Condition(source))
        {
            return;
        }

        var container = target;

        for (var i = 0; i < pathMap.Path.Count - 1; i++)
        {
            var intermediate = pathMap.Path[i];
            var next = UnwrappedReflection.GetValue(intermediate, container);

            if (next == null)
            {
                next = CreateIntermediate(map, pathMap, i);
                UnwrappedReflection.SetValue(intermediate, container, next);
            }

            container = next;
        }

        var leaf = pathMap.Path[^1];
        var rawValue = pathMap.SourceValueResolver(source, context);
        var value = MapCore(rawValue, null, leaf.PropertyType, null, context);

        if (value == null && IsNonNullableValueType(leaf.PropertyType))
        {
            return;
        }

        UnwrappedReflection.SetValue(leaf, container, value);
    }

    private static object CreateIntermediate(TypeMap map, PathMap pathMap, int index)
    {
        var path = pathMap.Path;
        var intermediate = path[index];

        // Only the class that declares a get-only property can create it, in its constructor.
        if (!intermediate.CanWrite)
        {
            throw new InvalidOperationException(
                $"{NullIntermediate(map, pathMap, intermediate)} and has no setter. " +
                $"Create {intermediate.Name} in {TypeNames.Of(intermediate.DeclaringType!)}'s constructor.");
        }

        // The container is a boxed copy of a struct, so an object set on it is lost. A class object reached through a
        // struct is the same object, so its container isn't a copy.
        if (index > 0 && path[index - 1].PropertyType.IsValueType)
        {
            throw new InvalidOperationException(
                $"{NullIntermediate(map, pathMap, intermediate)} inside a copy of the struct {path[index - 1].Name}, so an " +
                $"object created for it would be lost. " +
                PathAdvice.MapInstead(path, PathAdvice.OutermostStruct(path, index - 1), "its type"));
        }

        var type = intermediate.PropertyType;

        // CP-08: the first reason that applies. An interface is also abstract, and a struct has no parameterless
        // constructor that reflection sees.
        var reason = type.IsInterface ? "it is an interface"
            : type.IsAbstract ? "it is abstract"
            : Nullable.GetUnderlyingType(type) != null ? "it is a nullable struct"
            : type.GetConstructor(Type.EmptyTypes) == null ? "it has no public parameterless constructor"
            : null;

        if (reason != null)
        {
            var name = TypeNames.Of(type);
            throw new InvalidOperationException(
                $"{NullIntermediate(map, pathMap, intermediate)}, and the mapper can't create {name}: {reason}. " +
                PathAdvice.MapInstead(path, index, name));
        }

        return UnwrappedReflection.CreateInstance(type)!;
    }

    // Built only when CreateIntermediate throws: creating the object is the normal case and runs on every Map.
    private static string NullIntermediate(TypeMap map, PathMap pathMap, PropertyInfo intermediate) =>
        $"Can't map {TypeNames.Of(map.SourceType)} to {TypeNames.Of(map.DestinationType)}: " +
        $"ForPath '{pathMap.Expression}' needs {intermediate.Name}, which is null";

    private object? CreateDestination(object source, TypeMap map, ResolutionContext context)
    {
        if (map.CustomConstructor != null)
        {
            return map.CustomConstructor(source);
        }

        if (map.Constructor == null)
        {
            return UnwrappedReflection.CreateInstance(map.DestinationType);
        }

        var arguments = new object?[map.ConstructorParameterMaps.Count];

        for (var i = 0; i < arguments.Length; i++)
        {
            var parameterMap = map.ConstructorParameterMaps[i];

            // CP-02: a false Condition is checked first, so the value isn't computed.
            if (parameterMap.SourceValueResolver == null
                || (parameterMap.Condition != null && !parameterMap.Condition(source)))
            {
                // No value: honour the constructor's declared default, else type default.
                arguments[i] = parameterMap.HasDefaultValue
                    ? parameterMap.DefaultValue
                    : DefaultValue(parameterMap.ParameterType);
                continue;
            }

            var rawValue = parameterMap.SourceValueResolver(source, context);
            arguments[i] = rawValue == null
                ? DefaultValue(parameterMap.ParameterType)
                : MapCore(rawValue, null, parameterMap.ParameterType, null, context);
        }

        return UnwrappedReflection.Construct(map.Constructor, arguments);
    }

    private static TDestination? Cast<TDestination>(object? value)
        => value == null ? default : (TDestination)value;

    private static bool IsComplex(Type type)
        => type != typeof(object)
            && !TypeConversion.IsScalar(type)
            && !CollectionMapper.IsCollection(type);

    private static bool IsInstantiable(Type type)
        => !type.IsAbstract
            && !type.IsInterface
            && (type.IsValueType || type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length > 0);

    private static bool IsNonNullableValueType(Type type)
        => type.IsValueType && Nullable.GetUnderlyingType(type) == null;

    private static object? DefaultValue(Type type)
        => IsNonNullableValueType(type) ? UnwrappedReflection.CreateInstance(type) : null;
}
