namespace Maviray.Mapper.Internal;

/// <summary>
/// A compiled instruction for supplying a single constructor parameter when the destination type has
/// no parameterless constructor (e.g. positional records or immutable types).
/// </summary>
internal sealed class ConstructorParameterMap
{
    public ConstructorParameterMap(
        Type parameterType,
        Func<object, ResolutionContext, object?>? sourceValueResolver,
        Func<object, bool>? condition,
        bool hasDefaultValue,
        object? defaultValue)
    {
        ParameterType = parameterType;
        SourceValueResolver = sourceValueResolver;
        Condition = condition;
        HasDefaultValue = hasDefaultValue;
        DefaultValue = defaultValue;
    }

    public Type ParameterType { get; }

    /// <summary>Resolves the raw source value (boxed) for this parameter from the source and context; <c>null</c> means no source member matched.</summary>
    public Func<object, ResolutionContext, object?>? SourceValueResolver { get; }

    /// <summary>
    /// The <c>Condition</c> of the matching <c>ForMember</c>. When it returns <c>false</c> the parameter gets its default,
    /// and <see cref="SourceValueResolver"/> isn't called.
    /// </summary>
    public Func<object, bool>? Condition { get; }

    /// <summary>Whether the constructor declares a default value for this parameter (e.g. <c>p = 5</c>).</summary>
    public bool HasDefaultValue { get; }

    /// <summary>The constructor-declared default value, used when no source member resolves the parameter.</summary>
    public object? DefaultValue { get; }
}
