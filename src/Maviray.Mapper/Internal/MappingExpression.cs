using System.Linq.Expressions;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Default <see cref="IMappingExpression{TSource,TDestination}"/> implementation. Writes into a
/// <see cref="TypeMapConfiguration"/> and registers reverse maps into the owning profile's collection.
/// </summary>
internal sealed class MappingExpression<TSource, TDestination> : IMappingExpression<TSource, TDestination>
{
    private readonly TypeMapConfiguration _configuration;
    private readonly ICollection<TypeMapConfiguration> _registry;

    public MappingExpression(TypeMapConfiguration configuration, ICollection<TypeMapConfiguration> registry)
    {
        _configuration = configuration;
        _registry = registry;
    }

    public IMappingExpression<TSource, TDestination> ForMember<TMember>(
        Expression<Func<TDestination, TMember>> destinationMember,
        Action<IMemberConfigurationExpression<TSource, TDestination, TMember>> memberOptions)
    {
        var memberName = ReflectionHelper.GetMemberName(destinationMember);
        var member = _configuration.GetOrAddMember(memberName);
        memberOptions(new MemberConfigurationExpression<TSource, TDestination, TMember>(member));
        return this;
    }

    public IMappingExpression<TSource, TDestination> ForCtorParam(
        string ctorParamName,
        Action<ICtorParamConfigurationExpression<TSource>> paramOptions)
    {
        var ctorParam = _configuration.GetOrAddCtorParam(ctorParamName);
        var previous = ctorParam.ValueResolver;
        paramOptions(new CtorParamConfigurationExpression<TSource>(ctorParam));

        // CP-05: each MapFrom stores a new delegate, so an unchanged one means these options gave the parameter no value.
        if (ReferenceEquals(ctorParam.ValueResolver, previous))
        {
            throw new ArgumentException($"ForCtorParam '{ctorParamName}' needs MapFrom.", nameof(paramOptions));
        }

        return this;
    }

    public IMappingExpression<TSource, TDestination> ForPath<TMember>(
        Expression<Func<TDestination, TMember>> destinationPath,
        Action<IPathConfigurationExpression<TSource, TDestination, TMember>> pathOptions)
    {
        // CP-06: anything but a chain of properties from the destination would be read and set on another object.
        if (!ReflectionHelper.TryGetMemberPath(destinationPath, out var path))
        {
            throw new ArgumentException(
                $"ForPath '{destinationPath}' must be a chain of properties starting at the destination, " +
                "such as d => d.Shipping.City.",
                nameof(destinationPath));
        }

        var leaf = path[^1];

        // SD-02: a struct that holds the leaf is reached as a copy, so the value would be set on the copy and lost.
        if (path.Count > 1 && path[^2].PropertyType.IsValueType)
        {
            var holder = path[^2];
            var mapped = PathAdvice.OutermostStruct(path, path.Count - 2);
            throw new ArgumentException(
                $"ForPath can't set {leaf.Name} in '{destinationPath}': {holder.Name} is a struct, so the value would be set " +
                $"on a copy. {PathAdvice.MapInstead(path, mapped, "its type")}",
                nameof(destinationPath));
        }

        // SD-01: a private or init setter counts; only a property with no setter at all can never be set.
        if (!leaf.CanWrite)
        {
            throw new ArgumentException(
                $"ForPath can't set {leaf.Name} in '{destinationPath}': it has no setter.",
                nameof(destinationPath));
        }

        var configuration = _configuration.AddPath(path, destinationPath.ToString());
        pathOptions(new PathConfigurationExpression<TSource, TDestination, TMember>(configuration));

        // SD-09: a path without a value source is never compiled, so it would do nothing.
        if (!configuration.Ignored && configuration.ValueResolver == null)
        {
            throw new ArgumentException($"ForPath '{destinationPath}' needs MapFrom or Ignore.", nameof(pathOptions));
        }

        return this;
    }

    public IMappingExpression<TDestination, TSource> ReverseMap()
    {
        var reverse = new TypeMapConfiguration(typeof(TDestination), typeof(TSource));
        _registry.Add(reverse);
        return new MappingExpression<TDestination, TSource>(reverse, _registry);
    }

    public IMappingExpression<TSource, TDestination> ConvertUsing(Func<TSource, TDestination> converter)
    {
        _configuration.CustomConverter = source => converter((TSource)source);
        return this;
    }

    public IMappingExpression<TSource, TDestination> ConstructUsing(Func<TSource, TDestination> factory)
    {
        _configuration.CustomConstructor = source => factory((TSource)source);
        return this;
    }
}
