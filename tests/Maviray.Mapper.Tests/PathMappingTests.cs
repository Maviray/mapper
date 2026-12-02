using AwesomeAssertions;
using Xunit;

namespace Maviray.Mapper.Tests;

public class PathMappingTests
{
    private class Src { public string Value { get; set; } = ""; public Inner? Inner { get; set; } }
    private class Inner { public string Text { get; set; } = ""; }
    private class Dest { public Nested Nested { get; set; } = null!; }
    private class Nested { public string Leaf { get; set; } = ""; }

    private sealed class PathProfile : MappingProfile
    {
        public PathProfile() => CreateMap<Src, Dest>().ForPath(d => d.Nested.Leaf, o => o.MapFrom(s => s.Value));
    }

    private sealed class NullPathProfile : MappingProfile
    {
        public NullPathProfile() => CreateMap<Src, Dest>().ForPath(d => d.Nested.Leaf, o => o.MapFrom(s => s.Inner!.Text));
    }

    [Fact]
    public void ForPath_sets_a_nested_destination_member()
    {
        var d = new MappingConfiguration(new PathProfile()).CreateMapper().Map<Dest>(new Src { Value = "v" });
        d.Nested.Should().NotBeNull();
        d.Nested.Leaf.Should().Be("v");
    }

    [Fact]
    public void Null_source_path_maps_safely()
    {
        var mapper = new MappingConfiguration(new NullPathProfile()).CreateMapper();
        var act = () => mapper.Map<Dest>(new Src { Inner = null });
        act.Should().NotThrow();
    }
}
