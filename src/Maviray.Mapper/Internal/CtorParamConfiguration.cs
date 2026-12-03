namespace Maviray.Mapper.Internal;

/// <summary>
/// Per-constructor-parameter configuration captured by <c>ForCtorParam</c>. Holds a boxed value
/// resolver so the configuration model is non-generic and can be compiled uniformly into a
/// <see cref="ConstructorParameterMap"/>.
/// </summary>
internal sealed class CtorParamConfiguration
{
    public CtorParamConfiguration(string parameterName)
    {
        ParameterName = parameterName;
    }

    public string ParameterName { get; }

    /// <summary>Custom value resolver supplied by <c>MapFrom</c>; takes priority over conventions.</summary>
    public Func<object, ResolutionContext, object?>? ValueResolver { get; set; }
}
