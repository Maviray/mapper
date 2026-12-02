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
    /// Member-access and method chains are made null-safe automatically: when an intermediate link is
    /// <c>null</c> (e.g. <c>src =&gt; src.Address.City</c> with a <c>null</c> <c>Address</c>) the
    /// expression yields <c>null</c> instead of throwing a <see cref="NullReferenceException"/>.
    /// </summary>
    void MapFrom<TSourceMember>(Expression<Func<TSource, TSourceMember>> sourceMember);

    /// <summary>Resolves the member's value from an arbitrary function of the source.</summary>
    void MapFrom(Func<TSource, object?> resolver);

    /// <summary>
    /// Resolves the member's value from a function of the source and the <see cref="ResolutionContext"/>,
    /// giving access to the per-call <c>Items</c> supplied through <see cref="IMappingOperationOptions"/>.
    /// </summary>
    void MapFrom(Func<TSource, ResolutionContext, object?> resolver);

    /// <summary>Excludes this member from mapping entirely.</summary>
    void Ignore();

    /// <summary>Only maps this member when <paramref name="predicate"/> returns <c>true</c> for the source.</summary>
    void Condition(Func<TSource, bool> predicate);
}
