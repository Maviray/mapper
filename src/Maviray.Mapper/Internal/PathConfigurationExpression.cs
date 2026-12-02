using System.Linq.Expressions;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Default <see cref="IPathConfigurationExpression{TSource,TDestination,TMember}"/> implementation.
/// Translates the strongly-typed fluent calls into boxed delegates on a <see cref="PathConfiguration"/>.
/// </summary>
internal sealed class PathConfigurationExpression<TSource, TDestination, TMember>
    : IPathConfigurationExpression<TSource, TDestination, TMember>
{
    private readonly PathConfiguration _configuration;

    public PathConfigurationExpression(PathConfiguration configuration)
    {
        _configuration = configuration;
    }

    public void MapFrom<TSourceMember>(Expression<Func<TSource, TSourceMember>> sourceMember)
    {
        // Rewrite the selector so member/method chains short-circuit to null instead of throwing when
        // an intermediate link is null (e.g. src => src.Address.City with a null Address).
        var compiled = NullSafeExpressionRewriter.Rewrite(sourceMember).Compile();
        _configuration.ValueResolver = (source, _) => compiled((TSource)source);
    }

    public void MapFrom(Func<TSource, object?> resolver)
        => _configuration.ValueResolver = (source, _) => resolver((TSource)source);

    public void MapFrom(Func<TSource, ResolutionContext, object?> resolver)
        => _configuration.ValueResolver = (source, context) => resolver((TSource)source, context);

    public void Ignore()
        => _configuration.Ignored = true;

    public void Condition(Func<TSource, bool> predicate)
        => _configuration.Condition = source => predicate((TSource)source);
}
