using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>The options of <c>ForPath</c> besides <c>MapFrom</c>.</summary>
public class PathOptionTests
{
    private class Src { public string Value { get; set; } = ""; public bool Enabled { get; set; } }
    private class Dest { public Nested? Nested { get; set; } }
    private class Nested { public string Leaf { get; set; } = ""; }

    private sealed class IgnoredPathProfile : MappingProfile
    {
        // MapFrom as well, so that the path would be set if Ignore didn't take effect.
        public IgnoredPathProfile() => CreateMap<Src, Dest>().ForPath(d => d.Nested!.Leaf, o =>
        {
            o.MapFrom(s => s.Value);
            o.Ignore();
        });
    }

    private sealed class ConditionalPathProfile : MappingProfile
    {
        public ConditionalPathProfile() => CreateMap<Src, Dest>().ForPath(d => d.Nested!.Leaf, o =>
        {
            o.Condition(s => s.Enabled);
            o.MapFrom(s => s.Value);
        });
    }

    private static IObjectMapper Mapper(MappingProfile profile) => new MappingConfiguration(profile).CreateMapper();

    [Fact]
    public void ForPath_Ignore_leaves_the_path_unset()
    {
        var dest = Mapper(new IgnoredPathProfile()).Map<Dest>(new Src { Value = "v" });

        dest.Nested.Should().BeNull();
    }

    [Fact]
    public void ForPath_Condition_maps_only_when_true()
    {
        var mapper = Mapper(new ConditionalPathProfile());

        mapper.Map<Dest>(new Src { Enabled = true, Value = "v" }).Nested!.Leaf.Should().Be("v");
        mapper.Map<Dest>(new Src { Enabled = false, Value = "v" }).Nested.Should().BeNull();
    }
}
