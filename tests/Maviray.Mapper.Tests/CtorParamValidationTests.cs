using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>Configuration validation of <c>ForCtorParam</c>.</summary>
public class CtorParamValidationTests
{
    private class Src { public int X { get; set; } public string? City { get; set; } }
    private sealed record Rec(int X);

    private class TownDest
    {
        public TownDest(string? town) => Town = town;

        public string? Town { get; }
    }

    // Configures in a method, not the constructor: FromAssemblies creates every profile in this assembly.
    private sealed class RejectedCtorParamProfile : MappingProfile
    {
        public void EmptyOptions() => CreateMap<Src, TownDest>().ForCtorParam("town", o => { });

        public void EmptyOptionsAfterMapFrom() => CreateMap<Src, TownDest>()
            .ForCtorParam("town", o => o.MapFrom(s => s.City))
            .ForCtorParam("town", o => { });
    }

    [Fact]
    public void ForCtorParam_rejects_options_without_MapFrom()
    {
        var act = () => new RejectedCtorParamProfile().EmptyOptions();

        var exception = act.Should().Throw<ArgumentException>().Which;
        exception.Message.Should().Be("ForCtorParam 'town' needs MapFrom. (Parameter 'paramOptions')");
        exception.ParamName.Should().Be("paramOptions");
    }

    [Fact]
    public void ForCtorParam_needs_MapFrom_on_each_call()
    {
        var act = () => new RejectedCtorParamProfile().EmptyOptionsAfterMapFrom();

        var exception = act.Should().Throw<ArgumentException>().Which;
        exception.Message.Should().Be("ForCtorParam 'town' needs MapFrom. (Parameter 'paramOptions')");
        exception.ParamName.Should().Be("paramOptions");
    }

    private sealed class MissingParameterProfile : MappingProfile
    {
        public MissingParameterProfile() => CreateMap<Src, Rec>().ForCtorParam("missing", o => o.MapFrom(s => s.X));
    }

    [Fact]
    public void AssertConfigurationIsValid_reports_a_ForCtorParam_that_names_no_parameter()
    {
        var act = () => new MappingConfiguration(new MissingParameterProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().WithMessage("*missing*");
    }

    private static string Invalid(string line) => "Mapping configuration is invalid:" + Environment.NewLine + line;

    private static Action Validate(params MappingProfile[] profiles)
        => () => new MappingConfiguration(profiles).AssertConfigurationIsValid();

    private sealed class ForMemberBesideForCtorParamProfile : MappingProfile
    {
        public ForMemberBesideForCtorParamProfile() => CreateMap<Src, TownDest>()
            .ForCtorParam("town", o => o.MapFrom(s => s.City))
            .ForMember(d => d.Town, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void AssertConfigurationIsValid_reports_ForMember_beside_a_ForCtorParam()
        => Validate(new ForMemberBesideForCtorParamProfile()).Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Be(Invalid("Src -> TownDest: ForMember and ForCtorParam both configure [Town]"));

    private sealed class IgnoredBesideForCtorParamProfile : MappingProfile
    {
        public IgnoredBesideForCtorParamProfile() => CreateMap<Src, TownDest>()
            .ForCtorParam("town", o => o.MapFrom(s => s.City))
            .ForMember(d => d.Town, o => o.Ignore());
    }

    [Fact]
    public void AssertConfigurationIsValid_reports_an_ignored_ForMember_beside_a_ForCtorParam()
        => Validate(new IgnoredBesideForCtorParamProfile()).Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Be(Invalid("Src -> TownDest: ForMember and ForCtorParam both configure [Town]"));

    private sealed record NeedsZip(string? City, int Zip);

    private sealed class NeedsZipProfile : MappingProfile
    {
        public NeedsZipProfile() => CreateMap<Src, NeedsZip>();
    }

    [Fact]
    public void AssertConfigurationIsValid_reports_a_record_parameter_with_no_value()
        => Validate(new NeedsZipProfile()).Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Be(Invalid("Src -> NeedsZip: constructor parameters with no value [Zip]"));

    private sealed record NeedsNote(string? City, string? Note);

    private sealed class NeedsNoteProfile : MappingProfile
    {
        public NeedsNoteProfile() => CreateMap<Src, NeedsNote>();
    }

    [Fact]
    public void AssertConfigurationIsValid_reports_a_nullable_parameter_with_no_value()
        => Validate(new NeedsNoteProfile()).Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Be(Invalid("Src -> NeedsNote: constructor parameters with no value [Note]"));

    private class ZipDest
    {
        public ZipDest(string? city, int zip)
        {
            City = city;
            Zip = zip;
        }

        public string? City { get; }

        public int Zip { get; }
    }

    private sealed class ZipDestProfile : MappingProfile
    {
        public ZipDestProfile() => CreateMap<Src, ZipDest>();
    }

    [Fact]
    public void AssertConfigurationIsValid_names_the_parameter_as_declared()
        => Validate(new ZipDestProfile()).Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Be(Invalid("Src -> ZipDest: constructor parameters with no value [zip]"));

    private sealed class ConditionOnlyZipProfile : MappingProfile
    {
        public ConditionOnlyZipProfile() => CreateMap<Src, NeedsZip>().ForMember(d => d.Zip, o => o.Condition(s => true));
    }

    [Fact]
    public void A_Condition_alone_gives_a_parameter_no_value()
        => Validate(new ConditionOnlyZipProfile()).Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Be(Invalid("Src -> NeedsZip: constructor parameters with no value [Zip]"));

    private class ZipDefaultDest
    {
        public ZipDefaultDest(string? city, int zip = 1)
        {
            City = city;
            Zip = zip;
        }

        public string? City { get; }

        public int Zip { get; }
    }

    private sealed class ZipDefaultProfile : MappingProfile
    {
        public ZipDefaultProfile() => CreateMap<Src, ZipDefaultDest>();
    }

    [Fact]
    public void A_parameter_with_a_declared_default_is_valid()
        => Validate(new ZipDefaultProfile()).Should().NotThrow();

    private sealed class ZipCtorParamProfile : MappingProfile
    {
        public ZipCtorParamProfile() => CreateMap<Src, NeedsZip>().ForCtorParam("zip", o => o.MapFrom(s => 1));
    }

    [Fact]
    public void A_parameter_with_a_ForCtorParam_is_valid()
        => Validate(new ZipCtorParamProfile()).Should().NotThrow();

    private sealed class ZipMapFromProfile : MappingProfile
    {
        public ZipMapFromProfile() => CreateMap<Src, NeedsZip>().ForMember(d => d.Zip, o => o.MapFrom(s => 1));
    }

    [Fact]
    public void A_parameter_with_a_ForMember_MapFrom_is_valid()
        => Validate(new ZipMapFromProfile()).Should().NotThrow();

    private sealed class ZipIgnoredProfile : MappingProfile
    {
        public ZipIgnoredProfile() => CreateMap<Src, NeedsZip>().ForMember(d => d.Zip, o => o.Ignore());
    }

    [Fact]
    public void A_parameter_with_an_ignored_ForMember_is_valid()
        => Validate(new ZipIgnoredProfile()).Should().NotThrow();

    private class ZipSrc { public string? City { get; set; } public int Zip { get; set; } }

    private sealed class ZipSourceProfile : MappingProfile
    {
        public ZipSourceProfile() => CreateMap<ZipSrc, NeedsZip>();
    }

    [Fact]
    public void A_parameter_with_a_source_member_is_valid()
        => Validate(new ZipSourceProfile()).Should().NotThrow();

    private class ShippingDto { public string? City { get; set; } }
    private sealed record ShippedDest(ShippingDto? Shipping);

    private sealed class ShippedProfile : MappingProfile
    {
        public ShippedProfile()
            => CreateMap<Src, ShippedDest>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void A_parameter_whose_member_a_ForPath_fills_is_valid()
    {
        var configuration = new MappingConfiguration(new ShippedProfile());

        configuration.AssertConfigurationIsValid();
        configuration.CreateMapper().Map<ShippedDest>(new Src { City = "Oslo" }).Shipping!.City.Should().Be("Oslo");
    }

    private sealed class ZipConstructUsingProfile : MappingProfile
    {
        public ZipConstructUsingProfile() => CreateMap<Src, ZipDest>().ConstructUsing(s => new ZipDest(s.City, 0));
    }

    private class ZipChoiceDest
    {
        public ZipChoiceDest()
        {
        }

        public ZipChoiceDest(int zip) => Zip = zip;

        public int Zip { get; }
    }

    private sealed class ZipChoiceProfile : MappingProfile
    {
        public ZipChoiceProfile() => CreateMap<Src, ZipChoiceDest>();
    }

    [Fact]
    public void A_map_that_uses_no_parameterised_constructor_is_not_checked_for_parameters()
        => Validate(new ZipConstructUsingProfile(), new ZipChoiceProfile()).Should().NotThrow();
}
