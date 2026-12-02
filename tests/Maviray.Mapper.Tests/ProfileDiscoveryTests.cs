using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>
/// How a configuration finds its profiles. <see cref="MappingConfiguration.FromAssemblies"/> scans this whole test
/// assembly, so every profile in it must construct without throwing.
/// </summary>
public class ProfileDiscoveryTests
{
    private class DiscoverySource { public string Name { get; set; } = ""; }
    private class DiscoveryTarget { public string Label { get; set; } = ""; }
    private class Skipped { public string Label { get; set; } = ""; }
    private class SkippedTarget { public string Label { get; set; } = ""; }

    private sealed class DiscoveredProfile : MappingProfile
    {
        public DiscoveredProfile() => CreateMap<DiscoverySource, DiscoveryTarget>()
            .ForMember(d => d.Label, o => o.MapFrom(s => "discovered:" + s.Name));
    }

    private abstract class AbstractProfile : MappingProfile
    {
        protected AbstractProfile() => CreateMap<Skipped, SkippedTarget>()
            .ForMember(d => d.Label, o => o.MapFrom(s => "abstract"));
    }

    private sealed class ParameterizedProfile : MappingProfile
    {
        public ParameterizedProfile(string label) => CreateMap<Skipped, SkippedTarget>()
            .ForMember(d => d.Label, o => o.MapFrom(s => label));
    }

    private sealed class OpenGenericProfile<T> : MappingProfile { }

    private static MappingConfiguration FromThisAssembly()
        => MappingConfiguration.FromAssemblies(typeof(ProfileDiscoveryTests).Assembly);

    [Fact]
    public void FromAssemblies_builds_maps_from_the_profiles_it_finds()
    {
        var target = FromThisAssembly().CreateMapper().Map<DiscoveryTarget>(new DiscoverySource { Name = "x" });

        target.Label.Should().Be("discovered:x");
    }

    [Fact]
    public void FromAssemblies_skips_profiles_it_cannot_create()
    {
        var target = FromThisAssembly().CreateMapper().Map<SkippedTarget>(new Skipped { Label = "own" });

        target.Label.Should().Be("own");
    }

    [Fact]
    public void FromAssemblies_skips_open_generic_profiles()
    {
        var act = () => FromThisAssembly();

        act.Should().NotThrow();
    }

    [Fact]
    public void FromProfileCollection_builds_maps_from_the_given_profiles()
    {
        var mapper = MappingConfiguration.FromProfileCollection([new DiscoveredProfile()]).CreateMapper();

        mapper.Map<DiscoveryTarget>(new DiscoverySource { Name = "x" }).Label.Should().Be("discovered:x");
    }
}
