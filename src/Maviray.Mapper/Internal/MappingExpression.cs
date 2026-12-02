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
        paramOptions(new CtorParamConfigurationExpression<TSource>(ctorParam));
        return this;
    }

    public IMappingExpression<TSource, TDestination> ForPath<TMember>(
        Expression<Func<TDestination, TMember>> destinationPath,
        Action<IPathConfigurationExpression<TSource, TDestination, TMember>> pathOptions)
    {
        var path = ReflectionHelper.GetMemberPath(destinationPath);
        var configuration = _configuration.AddPath(path);
        pathOptions(new PathConfigurationExpression<TSource, TDestination, TMember>(configuration));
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
