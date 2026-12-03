using System.Globalization;
using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>Conversions between same-named members whose scalar types differ.</summary>
public class ScalarConversionTests
{
    private enum Status { Open = 1, Shipped = 2 }

    private static readonly Guid KnownId = new("3f2b8c1e-6a4d-4c2f-9e1b-7d5a0c8e4f21");

    private class NullableSource { public int? Value { get; set; } public int Plain { get; set; } }
    private class NullableTarget { public int Value { get; set; } public int? Plain { get; set; } }
    private class EnumSource { public int FromNumber { get; set; } public string FromText { get; set; } = ""; }
    private class EnumTarget { public Status FromNumber { get; set; } public Status FromText { get; set; } }
    private class GuidSource { public string Id { get; set; } = ""; }
    private class GuidTarget { public Guid Id { get; set; } }
    private class TextSource { public decimal Amount { get; set; } public Status Status { get; set; } public Guid Id { get; set; } }
    private class TextTarget { public string Amount { get; set; } = ""; public string Status { get; set; } = ""; public string Id { get; set; } = ""; }
    private class ConvertibleSource { public string Count { get; set; } = ""; public int Total { get; set; } }
    private class ConvertibleTarget { public int Count { get; set; } public long Total { get; set; } }

    private sealed class ConversionProfile : MappingProfile
    {
        public ConversionProfile()
        {
            CreateMap<NullableSource, NullableTarget>();
            CreateMap<EnumSource, EnumTarget>();
            CreateMap<GuidSource, GuidTarget>();
            CreateMap<TextSource, TextTarget>();
            CreateMap<ConvertibleSource, ConvertibleTarget>();
        }
    }

    private static IObjectMapper Mapper() => new MappingConfiguration(new ConversionProfile()).CreateMapper();

    [Fact]
    public void Converts_nullable_values()
    {
        var target = Mapper().Map<NullableTarget>(new NullableSource { Value = 5, Plain = 7 });

        target.Value.Should().Be(5);
        target.Plain.Should().Be(7);
    }

    [Fact]
    public void Converts_numbers_and_text_to_enums()
    {
        var target = Mapper().Map<EnumTarget>(new EnumSource { FromNumber = 2, FromText = "shipped" });

        target.FromNumber.Should().Be(Status.Shipped);
        target.FromText.Should().Be(Status.Shipped);
    }

    [Fact]
    public void Converts_text_to_a_Guid()
    {
        var target = Mapper().Map<GuidTarget>(new GuidSource { Id = KnownId.ToString() });

        target.Id.Should().Be(KnownId);
    }

    [Fact]
    public void Converts_values_to_text_in_the_invariant_culture()
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var target = Mapper().Map<TextTarget>(new TextSource { Amount = 1.5m, Status = Status.Shipped, Id = KnownId });

            target.Amount.Should().Be("1.5");
            target.Status.Should().Be("Shipped");
            target.Id.Should().Be(KnownId.ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Converts_between_IConvertible_types()
    {
        var target = Mapper().Map<ConvertibleTarget>(new ConvertibleSource { Count = "42", Total = 7 });

        target.Count.Should().Be(42);
        target.Total.Should().Be(7L);
    }

    [Fact]
    public void A_value_that_cannot_be_converted_fails_with_the_runtimes_exception()
    {
        var mapper = new MappingConfiguration().CreateMapper();

        var notAGuid = () => mapper.Map<Guid>("x");
        var notAMember = () => mapper.Map<Status>("nope");
        var tooLarge = () => mapper.Map<byte>(1000);

        notAGuid.Should().Throw<FormatException>();
        notAMember.Should().Throw<ArgumentException>();
        tooLarge.Should().Throw<OverflowException>();
    }
}
