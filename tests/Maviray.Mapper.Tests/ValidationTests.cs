using AwesomeAssertions;
using Xunit;

namespace Maviray.Mapper.Tests;

public class ValidationTests
{
    private class Src { public string Name { get; set; } = ""; }
    private class Dest { public string Name { get; set; } = ""; public string Extra { get; set; } = ""; }
    private class Complete { public string Name { get; set; } = ""; }
    private class Unrelated { public int Zip { get; set; } }
    private abstract class Abstract { public string Code { get; set; } = ""; }

    private sealed class Incomplete : MappingProfile { public Incomplete() => CreateMap<Src, Dest>(); }
    private sealed class Full : MappingProfile { public Full() => CreateMap<Src, Complete>(); }

    [Fact]
    public void AssertConfigurationIsValid_throws_when_a_destination_member_is_unmapped()
    {
        var act = () => new MappingConfiguration(new Incomplete()).AssertConfigurationIsValid();
        act.Should().Throw<InvalidOperationException>().WithMessage("*Extra*");
    }

    [Fact]
    public void AssertConfigurationIsValid_passes_for_a_complete_profile()
    {
        var act = () => new MappingConfiguration(new Full()).AssertConfigurationIsValid();
        act.Should().NotThrow();
    }

    [Fact]
    public void Map_for_an_undeclared_unconventional_pair_throws()
    {
        var mapper = new MappingConfiguration(new Full()).CreateMapper();
        var act = () => mapper.Map<Abstract>(new Unrelated { Zip = 1 });
        act.Should().Throw<InvalidOperationException>().WithMessage("No mapping configured*");
        var toScalar = () => mapper.Map<int>(new Unrelated { Zip = 1 });
        toScalar.Should().Throw<InvalidOperationException>().WithMessage("No mapping configured*");
    }
}
