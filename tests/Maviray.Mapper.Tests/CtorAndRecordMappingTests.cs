using AwesomeAssertions;
using Xunit;

namespace Maviray.Mapper.Tests;

public class CtorAndRecordMappingTests
{
    private class Src { public int Id { get; set; } public string Label { get; set; } = ""; public string Other { get; set; } = ""; }
    private sealed record Rec(int Id, string Label);
    private sealed record Rec2(int Id, string Renamed);
    private sealed class Built { public int Id { get; set; } public string Tag { get; set; } = ""; }

    private sealed class RecProfile : MappingProfile { public RecProfile() => CreateMap<Src, Rec>(); }

    private sealed class CtorParamProfile : MappingProfile
    {
        public CtorParamProfile() => CreateMap<Src, Rec2>().ForCtorParam("Renamed", o => o.MapFrom(s => s.Other));
    }

    private sealed class ConstructProfile : MappingProfile
    {
        public ConstructProfile() => CreateMap<Src, Built>()
            .ConstructUsing(s => new Built { Tag = "built-" + s.Id })
            .ForMember(d => d.Tag, o => o.Ignore());
    }

    [Fact]
    public void Maps_to_a_record_via_constructor()
    {
        var r = new MappingConfiguration(new RecProfile()).CreateMapper().Map<Rec>(new Src { Id = 4, Label = "x" });
        r.Should().Be(new Rec(4, "x"));
    }

    [Fact]
    public void ForCtorParam_supplies_a_named_parameter()
    {
        var r = new MappingConfiguration(new CtorParamProfile()).CreateMapper().Map<Rec2>(new Src { Id = 1, Other = "o" });
        r.Should().Be(new Rec2(1, "o"));
    }

    [Fact]
    public void ConstructUsing_builds_the_destination()
    {
        var b = new MappingConfiguration(new ConstructProfile()).CreateMapper().Map<Built>(new Src { Id = 9 });
        b.Tag.Should().Be("built-9");
        b.Id.Should().Be(9);
    }
}
