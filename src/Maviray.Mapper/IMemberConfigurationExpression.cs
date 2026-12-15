using System.Linq.Expressions;

namespace Maviray.Mapper;

/// <summary>
/// Configures how a single destination member is populated, used inside
/// <see cref="IMappingExpression{TSource,TDestination}.ForMember{TMember}"/>.
/// </summary>
/// <typeparam name="TSource">The source type.</typeparam>
/// <typeparam name="TDestination">The destination type.</typeparam>
/// <typeparam name="TMember">The destination member type.</typeparam>
public interface IMemberConfigurationExpression<TSource, TDestination, TMember>
{
    /// <summary>
    /// Resolves the member's value from the given source expression (e.g. <c>src =&gt; src.Other</c>).
    /// Member-access and method chains are made null-safe automatically: when a link is <c>null</c>
    /// (e.g. <c>src =&gt; src.Address!.City</c> with a <c>null</c> <c>Address</c>), the whole expression yields
    /// <c>null</c> instead of throwing a <see cref="NullReferenceException"/>.
    /// </summary>
    /// <remarks>
    /// A chain inside a nested lambda, a branch of a conditional, an operand of <c>??</c>, or the right operand of
    /// <c>&amp;&amp;</c> or <c>||</c> yields the default of that part's type instead, so an explicit fallback still applies:
    /// <c>src =&gt; src.Address!.City ?? "n/a"</c> gives <c>"n/a"</c>. Write <c>!</c> after a nullable member, as here: an
    /// expression tree can't hold <c>?.</c>, and the mapper guards the chain anyway.
    /// </remarks>
    void MapFrom<TSourceMember>(Expression<Func<TSource, TSourceMember>> sourceMember);

    /// <summary>Resolves the member's value from an arbitrary function of the source.</summary>
    void MapFrom(Func<TSource, object?> resolver);

    /// <summary>
    /// Resolves the member's value from a function of the source and the <see cref="ResolutionContext"/>,
    /// giving access to the per-call <c>Items</c> supplied through <see cref="IMappingOperationOptions"/>.
    /// </summary>
    void MapFrom(Func<TSource, ResolutionContext, object?> resolver);

    /// <summary>Excludes this member from mapping entirely.</summary>
    /// <remarks>
    /// For a member that the constructor the map uses sets, the matching parameter gets its declared default, else the
    /// default of its type, and never the source member of the same name.
    /// </remarks>
    void Ignore();

    /// <summary>Only maps this member when <paramref name="predicate"/> returns <c>true</c> for the source.</summary>
    /// <remarks>
    /// For a member that the constructor the map uses sets, the predicate runs before the constructor is called. When it
    /// returns <c>false</c>, the matching parameter gets its declared default, else the default of its type, and the
    /// member's value isn't computed.
    /// </remarks>
    void Condition(Func<TSource, bool> predicate);
}
