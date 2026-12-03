using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>The nullable annotations of the public API: a null comes back only for a null source, resolvers and per-call items may be null, and nothing else is.</summary>
public class PublicApiNullabilityTests
{
    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    // A NullabilityInfoContext isn't thread-safe, so each read gets its own.
    private static NullabilityInfo Of(ParameterInfo parameter) => new NullabilityInfoContext().Create(parameter);

    private static NullabilityInfo Of(PropertyInfo property) => new NullabilityInfoContext().Create(property);

    private static MethodInfo[] MapOverloads()
        => typeof(IObjectMapper).GetMethods().Where(method => method.Name == nameof(IObjectMapper.Map)).ToArray();

    private static bool IsReference(Type type) => !type.IsValueType && !type.IsGenericParameter;

    [Fact]
    public void Map_returns_null_only_for_a_null_source_or_destination()
    {
        var overloads = MapOverloads();
        overloads.Should().HaveCount(7);

        foreach (var map in overloads)
        {
            Of(map.ReturnParameter).ReadState.Should().Be(NullabilityState.Nullable, map.ToString());
            map.ReturnParameter.GetCustomAttributes<NotNullIfNotNullAttribute>().Select(attribute => attribute.ParameterName)
                .Should().BeEquivalentTo(
                    map.GetParameters().Select(parameter => parameter.Name).Where(name => name is "source" or "destination"),
                    map.ToString());
        }
    }

    [Fact]
    public void Map_accepts_a_null_object_source()
    {
        var sources = MapOverloads()
            .Select(map => map.GetParameters()[0])
            .Where(parameter => parameter.ParameterType == typeof(object))
            .ToArray();

        sources.Should().HaveCount(3);
        sources.Should().OnlyContain(source => Of(source).ReadState == NullabilityState.Nullable);
    }

    [Fact]
    public void Resolvers_may_return_null()
    {
        var resolvers = new[]
            {
                typeof(IMemberConfigurationExpression<,,>),
                typeof(ICtorParamConfigurationExpression<>),
                typeof(IPathConfigurationExpression<,,>),
            }
            .SelectMany(type => type.GetMethods())
            .Where(method => method.Name == "MapFrom" && !method.IsGenericMethod)
            .Select(method => method.GetParameters()[0])
            .ToArray();

        resolvers.Should().HaveCount(6);
        // Last(), not [^1]: OnlyContain takes an expression tree, which can't hold an index-from-end.
        resolvers.Should().OnlyContain(resolver => Of(resolver).GenericTypeArguments.Last().ReadState == NullabilityState.Nullable);
    }

    [Fact]
    public void Items_values_may_be_null()
    {
        foreach (var items in new[]
                 {
                     typeof(IMappingOperationOptions).GetProperty(nameof(IMappingOperationOptions.Items))!,
                     typeof(ResolutionContext).GetProperty(nameof(ResolutionContext.Items))!,
                 })
        {
            var info = Of(items);
            info.ReadState.Should().Be(NullabilityState.NotNull);
            info.GenericTypeArguments[0].ReadState.Should().Be(NullabilityState.NotNull);
            info.GenericTypeArguments[1].ReadState.Should().Be(NullabilityState.Nullable);
        }
    }

    [Fact]
    public void Every_reference_in_the_public_API_is_not_null_except_the_nullable_ones()
    {
        // Protected members are part of the public API too: MappingProfile.CreateMap is one.
        const BindingFlags declaredAndProtected = Declared | BindingFlags.NonPublic;
        static bool IsVisible(MethodBase? member)
            => member is { IsPublic: true } or { IsFamily: true } or { IsFamilyOrAssembly: true };

        var types = typeof(IObjectMapper).Assembly.GetExportedTypes();
        var methods = types
            .SelectMany(type => type.GetMethods(declaredAndProtected))
            .Where(method => !method.IsSpecialName && IsVisible(method))
            .Cast<MethodBase>()
            .Concat(types.SelectMany(type => type.GetConstructors(declaredAndProtected)).Where(IsVisible))
            .ToArray();

        var positions = new List<(string Name, NullabilityState State)>();

        // Records every reference position: the member's own type, then its array elements and generic arguments.
        void Walk(string name, Type type, NullabilityInfo info)
        {
            if (IsReference(type))
            {
                positions.Add((name, info.ReadState));
            }

            if (info.ElementType is { } element)
            {
                Walk(name + "[]", type.GetElementType()!, element);
            }

            var arguments = type.IsGenericType ? type.GetGenericArguments() : Type.EmptyTypes;
            for (var i = 0; i < info.GenericTypeArguments.Length; i++)
            {
                Walk($"{name}<{i}>", arguments[i], info.GenericTypeArguments[i]);
            }
        }

        foreach (var parameter in methods
                     .SelectMany(method => method.GetParameters())
                     .Concat(methods.OfType<MethodInfo>().Select(method => method.ReturnParameter)))
        {
            var parameterName = string.IsNullOrEmpty(parameter.Name) ? "return" : parameter.Name;
            Walk($"{parameter.Member.DeclaringType!.Name}.{parameter.Member.Name}({parameterName})", parameter.ParameterType, Of(parameter));
        }

        foreach (var property in types
                     .SelectMany(type => type.GetProperties(declaredAndProtected))
                     .Where(property => IsVisible(property.GetMethod ?? property.SetMethod)))
        {
            Walk($"{property.DeclaringType!.Name}.{property.Name}", property.PropertyType, Of(property));
        }

        // The facts above cover each of these: Map's object sources and non-generic return, the resolvers' results,
        // and the values of Items.
        positions
            .Where(position => position.State != NullabilityState.NotNull)
            .Select(position => position.Name)
            .Should().BeEquivalentTo(
            [
                "ICtorParamConfigurationExpression`1.MapFrom(resolver)<1>",
                "ICtorParamConfigurationExpression`1.MapFrom(resolver)<2>",
                "IMappingOperationOptions.Items<1>",
                "IMemberConfigurationExpression`3.MapFrom(resolver)<1>",
                "IMemberConfigurationExpression`3.MapFrom(resolver)<2>",
                "IObjectMapper.Map(return)",
                "IObjectMapper.Map(source)",
                "IObjectMapper.Map(source)",
                "IObjectMapper.Map(source)",
                "IPathConfigurationExpression`3.MapFrom(resolver)<1>",
                "IPathConfigurationExpression`3.MapFrom(resolver)<2>",
                "ResolutionContext.Items<1>",
            ]);

        // The public API has 74 reference positions today, so a sweep that collects fewer has lost some.
        positions.Should().HaveCountGreaterThanOrEqualTo(74);
    }
}
