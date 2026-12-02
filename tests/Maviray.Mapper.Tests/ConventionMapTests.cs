using AwesomeAssertions;
using Xunit;

namespace Maviray.Mapper.Tests;

public class ConventionMapTests
{
    private class A { public int Id { get; set; } public string Name { get; set; } = ""; }
    private class B { public int Id { get; set; } public string Name { get; set; } = ""; }
    private sealed class Empty : MappingProfile { }

    [Fact]
    public void Builds_an_undeclared_map_on_demand_when_members_align()
    {
        var b = new MappingConfiguration(new Empty()).CreateMapper().Map<B>(new A { Id = 2, Name = "n" });
        b.Id.Should().Be(2);
        b.Name.Should().Be("n");
    }
}
