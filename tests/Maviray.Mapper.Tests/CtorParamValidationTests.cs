using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>Configuration validation of <c>ForCtorParam</c>.</summary>
public class CtorParamValidationTests
{
    private class Src { public int X { get; set; } }
    private sealed record Rec(int X);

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
