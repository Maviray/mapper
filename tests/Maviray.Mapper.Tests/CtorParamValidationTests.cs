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
}
