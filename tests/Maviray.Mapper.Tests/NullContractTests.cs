using System.Reflection;
using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>The null inputs the public API tolerates, and what the engine does with null values.</summary>
public class NullContractTests
{
    private class Src { public string Name { get; set; } = ""; }
    private class Dest { public string Name { get; set; } = ""; }

    private class ScopeSrc { }
    private class ScopeDest { public string? Scoped { get; set; } }

    private class CountSrc { }
    private class CountDest { public int Count { get; set; } }

    private sealed class NamePrefixProfile : MappingProfile
    {
        public NamePrefixProfile() => CreateMap<Src, Dest>()
            .ForMember(d => d.Name, o => o.MapFrom(s => "profile:" + s.Name));
    }

    private sealed class NullItemProfile : MappingProfile
    {
        public NullItemProfile() => CreateMap<ScopeSrc, ScopeDest>()
            .ForMember(d => d.Scoped, o => o.MapFrom((_, ctx) => ctx.Items["scope"] ?? "none"));
    }

    private sealed class NullResolverProfile : MappingProfile
    {
        // The two-argument overload: a one-argument lambda returning null is ambiguous between MapFrom(Func) and MapFrom(Expression).
        public NullResolverProfile() => CreateMap<CountSrc, CountDest>()
            .ForMember(d => d.Count, o => o.MapFrom((_, _) => null));
    }

    private static IObjectMapper Mapper(MappingProfile profile) => new MappingConfiguration(profile).CreateMapper();

    [Fact]
    public void A_null_profile_in_the_list_is_skipped()
    {
        var mapper = new MappingConfiguration(new NamePrefixProfile(), null!).CreateMapper();

        mapper.Map<Dest>(new Src { Name = "n" }).Name.Should().Be("profile:n");
    }

    [Fact]
    public void A_null_profile_list_gives_a_configuration_without_maps()
    {
        var mapper = new MappingConfiguration((IEnumerable<MappingProfile>)null!).CreateMapper();

        mapper.Map<Dest>(new Src { Name = "n" }).Name.Should().Be("n");
    }

    [Fact]
    public void FromAssemblies_skips_a_null_assembly()
    {
        var mapper = MappingConfiguration.FromAssemblies(null!, typeof(NullContractTests).Assembly).CreateMapper();

        mapper.Map<Dest>(new Src { Name = "n" }).Name.Should().Be("profile:n");
    }

    [Fact]
    public void FromAssemblies_with_a_null_array_gives_a_configuration_without_maps()
    {
        var mapper = MappingConfiguration.FromAssemblies((Assembly[])null!).CreateMapper();

        mapper.Map<Dest>(new Src { Name = "n" }).Name.Should().Be("n");
    }

    [Fact]
    public void Map_with_a_null_options_delegate_maps_as_without_options()
    {
        var dest = Mapper(new NamePrefixProfile()).Map<Dest>(new Src { Name = "n" }, null!);

        dest.Name.Should().Be("profile:n");
    }

    [Fact]
    public void Non_generic_Map_with_a_null_source_type_uses_the_runtime_type()
    {
        var result = Mapper(new NamePrefixProfile()).Map(new Src { Name = "n" }, null!, typeof(Dest));

        result.Should().BeOfType<Dest>().Which.Name.Should().Be("profile:n");
    }

    [Fact]
    public void A_null_item_reaches_the_resolver()
    {
        var dest = Mapper(new NullItemProfile()).Map<ScopeDest>(new ScopeSrc(), opts => opts.Items["scope"] = null);

        dest.Scoped.Should().Be("none");
    }

    [Fact]
    public void A_resolver_returning_null_leaves_a_value_type_member_unchanged()
    {
        var existing = new CountDest { Count = 5 };

        var result = Mapper(new NullResolverProfile()).Map(new CountSrc(), existing);

        result.Should().BeSameAs(existing);
        result.Count.Should().Be(5);
    }
}
