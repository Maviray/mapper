using System.Linq.Expressions;

namespace Maviray.Mapper;

/// <summary>
/// Fluent configuration for a single source-to-destination map, returned by
/// <see cref="MappingProfile"/>'s <c>CreateMap</c>. It exposes the configuration methods for that map.
/// </summary>
/// <typeparam name="TSource">The source type.</typeparam>
/// <typeparam name="TDestination">The destination type.</typeparam>
public interface IMappingExpression<TSource, TDestination>
{
    /// <summary>Configures how a specific destination member is mapped.</summary>
    /// <remarks>
    /// The map sets the member through its setter, or passes it to a parameter of the same name of the constructor the
    /// map uses. <see cref="MappingConfiguration.AssertConfigurationIsValid"/> reports a member it can do neither for,
    /// such as a get-only property that isn't a parameter of that constructor, a field, or a property whose setter is
    /// private to a base class. A get-only property is reported even when another constructor has a parameter of its
    /// name, if the class also has a parameterless constructor, which the map then uses. It also reports a member whose
    /// parameter <see cref="ForCtorParam"/> configures as well; while mapping, the <see cref="ForCtorParam"/> value is
    /// used. Options that call neither MapFrom nor Ignore, such as a <c>Condition</c> alone, give no value when the
    /// source has no member of the same name, and are reported. On a member that a <see cref="ForPath{TMember}"/> fills,
    /// including one the constructor sets, put the <c>Condition</c> on the <see cref="ForPath{TMember}"/>.
    /// </remarks>
    /// <param name="destinationMember">
    /// Selects a member of the destination itself, e.g. <c>dest =&gt; dest.FullName</c>. For a nested member, such as
    /// <c>dest =&gt; dest.Address.City</c>, use <see cref="ForPath{TMember}"/>.
    /// </param>
    /// <param name="memberOptions">Configures the member (MapFrom / Ignore / Condition).</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationMember"/> doesn't select a member of the destination itself.
    /// </exception>
    IMappingExpression<TSource, TDestination> ForMember<TMember>(
        Expression<Func<TDestination, TMember>> destinationMember,
        Action<IMemberConfigurationExpression<TSource, TDestination, TMember>> memberOptions);

    /// <summary>
    /// Configures how a specific destination constructor parameter is mapped. Use this for records and other
    /// constructor-initialized types whose parameters have no matching settable property, or to
    /// override the convention-based (same-name) resolution of a constructor parameter. The
    /// <paramref name="ctorParamName"/> must match a parameter name of the constructor selected for
    /// the destination.
    /// </summary>
    /// <remarks>
    /// <see cref="MappingConfiguration.AssertConfigurationIsValid"/> reports a parameter of that constructor that gets no
    /// value. Give it one with a source member of the same name, <see cref="ForCtorParam"/>, <c>Ignore</c> on its member,
    /// which passes its default, or a declared default.
    /// </remarks>
    /// <param name="ctorParamName">The constructor parameter name (case-insensitive), e.g. <c>"x"</c>.</param>
    /// <param name="paramOptions">Configures the parameter. It must call MapFrom.</param>
    /// <exception cref="ArgumentException"><paramref name="paramOptions"/> doesn't call MapFrom.</exception>
    IMappingExpression<TSource, TDestination> ForCtorParam(
        string ctorParamName,
        Action<ICtorParamConfigurationExpression<TSource>> paramOptions);

    /// <summary>
    /// Configures how a nested destination path is mapped. The <paramref name="destinationPath"/> is a chain of properties
    /// starting at the destination (e.g. <c>dest =&gt; dest.Destination.Value</c>); intermediate objects along the path
    /// are created on demand when they are <c>null</c>.
    /// </summary>
    /// <remarks>
    /// An intermediate object that is <c>null</c> is created when its property has a setter and its type is a class
    /// that isn't abstract and has a public parameterless constructor. Otherwise <c>Map</c> throws
    /// <see cref="InvalidOperationException"/>, naming the property, why the mapper can't create it, and what to do: for
    /// example, for a type without a public parameterless constructor, such as a positional record, map the property
    /// with <c>ForMember</c>, or with <c>ForPath</c> when it is nested, and a map for its type. It also throws
    /// when the object would be created inside a copy of a struct, where it would be lost. An object that isn't
    /// <c>null</c>, such as one the destination's constructor creates, is used as it is.
    /// </remarks>
    /// <param name="destinationPath">
    /// Selects the nested destination member with a chain of properties starting at the destination, e.g.
    /// <c>dest =&gt; dest.A.B</c>. The destination may be cast to a base class or an interface it implements, as the
    /// compiler writes in a generic helper.
    /// </param>
    /// <param name="pathOptions">Configures the path (MapFrom / Ignore / Condition). It must call MapFrom or Ignore.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationPath"/> isn't a chain of instance properties starting at the destination: it uses a
    /// static property, a field, a method call, an indexer, a cast inside the chain, a cast of the destination to a type
    /// it isn't, such as a derived class, or a captured variable. Also thrown when the last property has no setter (a
    /// private or <c>init</c> setter counts), when the property that holds the last one is a struct, so the value would
    /// be set on a copy, and when <paramref name="pathOptions"/> calls neither MapFrom nor Ignore.
    /// </exception>
    IMappingExpression<TSource, TDestination> ForPath<TMember>(
        Expression<Func<TDestination, TMember>> destinationPath,
        Action<IPathConfigurationExpression<TSource, TDestination, TMember>> pathOptions);

    /// <summary>
    /// Creates the reverse map (<typeparamref name="TDestination"/> -&gt; <typeparamref name="TSource"/>)
    /// using conventions, and returns it for further configuration.
    /// </summary>
    IMappingExpression<TDestination, TSource> ReverseMap();

    /// <summary>Converts the whole pair with a custom function instead of member-by-member mapping.</summary>
    /// <remarks>
    /// Return a non-null object for a non-null source, even when <typeparamref name="TDestination"/> is a nullable type:
    /// <see cref="IObjectMapper"/>'s <c>Map</c> tells the compiler its result isn't <c>null</c> when the source isn't.
    /// </remarks>
    IMappingExpression<TSource, TDestination> ConvertUsing(Func<TSource, TDestination> converter);

    /// <summary>Constructs the destination instance with a custom factory (e.g. for immutable types).</summary>
    /// <remarks>
    /// Return a non-null object, even when <typeparamref name="TDestination"/> is a nullable type:
    /// <see cref="IObjectMapper"/>'s <c>Map</c> tells the compiler its result isn't <c>null</c> when the source isn't.
    /// </remarks>
    IMappingExpression<TSource, TDestination> ConstructUsing(Func<TSource, TDestination> factory);
}
