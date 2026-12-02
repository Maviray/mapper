using System.Linq.Expressions;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Default <see cref="ICtorParamConfigurationExpression{TSource}"/> implementation. Translates the
/// strongly-typed fluent calls into a boxed delegate on a <see cref="CtorParamConfiguration"/>.
/// </summary>
internal sealed class CtorParamConfigurationExpression<TSource> : ICtorParamConfigurationExpression<TSource>
{
    private readonly CtorParamConfiguration _configuration;

    public CtorParamConfigurationExpression(CtorParamConfiguration configuration)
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
}
