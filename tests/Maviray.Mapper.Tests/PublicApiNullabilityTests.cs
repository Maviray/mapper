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
    public void Every_other_reference_in_the_public_API_is_not_null()
    {
        var types = typeof(IObjectMapper).Assembly.GetExportedTypes();
        var methods = types
            .SelectMany(type => type.GetMethods(Declared))
            .Where(method => !method.IsSpecialName)
            .Cast<MethodBase>()
            .Concat(types.SelectMany(type => type.GetConstructors(Declared)))
            .ToArray();

        // The sources and returns of IObjectMapper.Map are nullable; the facts above cover them.
        static bool IsMap(MemberInfo member) => member.DeclaringType == typeof(IObjectMapper) && member.Name == nameof(IObjectMapper.Map);

        var parameters = methods
            .SelectMany(method => method.GetParameters())
            .Where(parameter => !(IsMap(parameter.Member) && parameter.Name == "source"))
            .Concat(methods.OfType<MethodInfo>().Where(method => !IsMap(method)).Select(method => method.ReturnParameter))
            .Where(parameter => IsReference(parameter.ParameterType))
            .Select(parameter => (
                Name: $"{parameter.Member.DeclaringType!.Name}.{parameter.Member.Name}({parameter.Name ?? "return"})",
                Of(parameter).ReadState));

        var properties = types
            .SelectMany(type => type.GetProperties(Declared))
            .Where(property => IsReference(property.PropertyType))
            .Select(property => (Name: $"{property.DeclaringType!.Name}.{property.Name}", Of(property).ReadState));

        parameters.Concat(properties)
            .Where(reference => reference.ReadState != NullabilityState.NotNull)
            .Select(reference => reference.Name)
            .Should().BeEmpty();
    }
}
