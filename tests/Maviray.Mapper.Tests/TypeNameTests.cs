using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>Messages write a type as C# does, not as <c>Type.Name</c> does (CP-07).</summary>
public class TypeNameTests
{
    private class Src { public string? City { get; set; } }

    private class Box { public string? City { get; set; } }

    private class Wrapper<T> { public T? Value { get; set; } }

    private class Pair<TFirst, TSecond>
    {
        public TFirst? First { get; set; }
        public TSecond? Second { get; set; }
    }

    private class Holder<T>
    {
        public Box? Shipping { get; }
        public T? Extra { get; set; }
    }

    private static string Invalid(string line) => "Mapping configuration is invalid:" + Environment.NewLine + line;

    private sealed class NestedProfile : MappingProfile
    {
        public NestedProfile() => CreateMap<Src, Wrapper<int?[]>>();
    }

    private sealed class PairProfile : MappingProfile
    {
        public PairProfile() => CreateMap<Src, Pair<Box, int?>>();
    }

    private sealed class JaggedProfile : MappingProfile
    {
        public JaggedProfile() => CreateMap<Src, Wrapper<Box[][]>>();
    }

    private sealed class HolderProfile : MappingProfile
    {
        public HolderProfile() => CreateMap<Src, Holder<Box>>()
            .ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void AssertConfigurationIsValid_writes_a_nested_type_name_as_CSharp_does()
    {
        var act = () => new MappingConfiguration(new NestedProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            Invalid("Src -> Wrapper<Int32?[]>: unmapped destination members [Value]"));
    }

    [Fact]
    public void AssertConfigurationIsValid_separates_generic_arguments_with_a_comma()
    {
        var act = () => new MappingConfiguration(new PairProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().StartWith(
            Invalid("Src -> Pair<Box, Int32?>: "));
    }

    [Fact]
    public void AssertConfigurationIsValid_writes_a_jagged_array_as_CSharp_does()
    {
        var act = () => new MappingConfiguration(new JaggedProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().StartWith(
            Invalid("Src -> Wrapper<Box[][]>: "));
    }

    [Fact]
    public void Map_writes_a_generic_destination_as_CSharp_does()
    {
        var mapper = new MappingConfiguration(new HolderProfile()).CreateMapper();

        var act = () => mapper.Map<Holder<Box>>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to Holder<Box>: ForPath 'd => d.Shipping.City' needs Shipping, which is null and has no " +
            "setter. Create Shipping in Holder<Box>'s constructor.");
    }
}
