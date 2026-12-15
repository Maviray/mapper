using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary><c>Ignore</c> and <c>Condition</c> on a member that the destination's constructor sets.</summary>
public class CtorMemberOptionTests
{
    private class Src
    {
        public string? Town { get; set; } = "fromTown";
        public string? City { get; set; } = "fromCity";
        public int Zip { get; set; } = 5;
    }

    private class TownDest
    {
        public TownDest(string? town) => Town = town;

        public string? Town { get; }
    }

    private class TownWithDefault
    {
        public TownWithDefault(string? town = "none") => Town = town;

        public string? Town { get; }
    }

    private sealed record ZipRecord(int Zip);

    private static IObjectMapper Mapper(MappingProfile profile) => new MappingConfiguration(profile).CreateMapper();

    private sealed class IgnoredProfile : MappingProfile
    {
        public IgnoredProfile() => CreateMap<Src, TownDest>().ForMember(d => d.Town, o => o.Ignore());
    }

    [Fact]
    public void Ignore_on_a_constructor_member_passes_the_type_default()
        => Mapper(new IgnoredProfile()).Map<TownDest>(new Src()).Town.Should().BeNull();

    private sealed class IgnoredWithDefaultProfile : MappingProfile
    {
        public IgnoredWithDefaultProfile() => CreateMap<Src, TownWithDefault>().ForMember(d => d.Town, o => o.Ignore());
    }

    [Fact]
    public void Ignore_on_a_constructor_member_passes_the_declared_default()
        => Mapper(new IgnoredWithDefaultProfile()).Map<TownWithDefault>(new Src()).Town.Should().Be("none");

    private sealed class IgnoredRecordProfile : MappingProfile
    {
        public IgnoredRecordProfile() => CreateMap<Src, ZipRecord>().ForMember(d => d.Zip, o => o.Ignore());
    }

    [Fact]
    public void Ignore_on_a_record_member_passes_the_type_default()
        => Mapper(new IgnoredRecordProfile()).Map<ZipRecord>(new Src()).Zip.Should().Be(0);

    private sealed class FalseConditionProfile : MappingProfile
    {
        public FalseConditionProfile() => CreateMap<Src, TownDest>().ForMember(d => d.Town, o =>
        {
            o.Condition(s => false);
            o.MapFrom(s => Count());
        });

        public int Calls { get; private set; }

        private string Count()
        {
            Calls++;
            return "fromCity";
        }
    }

    [Fact]
    public void A_false_Condition_passes_the_default_without_computing_the_value()
    {
        var profile = new FalseConditionProfile();

        var town = Mapper(profile).Map<TownDest>(new Src()).Town;

        town.Should().BeNull();
        profile.Calls.Should().Be(0);
    }

    private sealed class TrueConditionProfile : MappingProfile
    {
        public TrueConditionProfile() => CreateMap<Src, TownDest>().ForMember(d => d.Town, o =>
        {
            o.Condition(s => true);
            o.MapFrom(s => s.City);
        });
    }

    [Fact]
    public void A_true_Condition_passes_the_MapFrom_value()
        => Mapper(new TrueConditionProfile()).Map<TownDest>(new Src()).Town.Should().Be("fromCity");

    private sealed class TrueConditionOnlyProfile : MappingProfile
    {
        public TrueConditionOnlyProfile() => CreateMap<Src, TownDest>().ForMember(d => d.Town, o => o.Condition(s => true));
    }

    [Fact]
    public void A_true_Condition_without_MapFrom_passes_the_source_member()
        => Mapper(new TrueConditionOnlyProfile()).Map<TownDest>(new Src()).Town.Should().Be("fromTown");

    private class TownOnlySrc { public string? Town { get; set; } = "fromTown"; }

    private class TwoCtorDest
    {
        public TwoCtorDest(string? town)
        {
            Town = town;
            Used = "short";
        }

        public TwoCtorDest(string? town, string? zip)
        {
            Town = town;
            Zip = zip;
            Used = "long";
        }

        public string? Town { get; }

        public string? Zip { get; }

        public string Used { get; }
    }

    private sealed class TwoCtorIgnoredProfile : MappingProfile
    {
        public TwoCtorIgnoredProfile() => CreateMap<TownOnlySrc, TwoCtorDest>().ForMember(d => d.Town, o => o.Ignore());
    }

    [Fact]
    public void Ignore_does_not_change_which_constructor_is_used()
    {
        var dest = Mapper(new TwoCtorIgnoredProfile()).Map<TwoCtorDest>(new TownOnlySrc());

        dest.Used.Should().Be("short");
        dest.Town.Should().BeNull();
    }

    private sealed class CtorParamOverIgnoreProfile : MappingProfile
    {
        public CtorParamOverIgnoreProfile() => CreateMap<Src, TownDest>()
            .ForCtorParam("town", o => o.MapFrom(s => s.City))
            .ForMember(d => d.Town, o => o.Ignore());
    }

    [Fact]
    public void ForCtorParam_still_wins_over_an_ignored_ForMember()
        => Mapper(new CtorParamOverIgnoreProfile()).Map<TownDest>(new Src()).Town.Should().Be("fromCity");

    private sealed class CtorParamOverConditionProfile : MappingProfile
    {
        public CtorParamOverConditionProfile() => CreateMap<Src, TownDest>()
            .ForCtorParam("town", o => o.MapFrom(s => s.City))
            .ForMember(d => d.Town, o => o.Condition(s => false));
    }

    [Fact]
    public void ForCtorParam_still_wins_over_a_false_Condition()
        => Mapper(new CtorParamOverConditionProfile()).Map<TownDest>(new Src()).Town.Should().Be("fromCity");
}
