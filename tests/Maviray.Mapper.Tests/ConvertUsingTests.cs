using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary><c>ConvertUsing</c> replaces member-by-member mapping for a pair of types.</summary>
public class ConvertUsingTests
{
    private class Pair { public int A { get; set; } public int B { get; set; } }
    private class PairSum { public int Total { get; set; } }
    private class PairWithExtra { public int Total { get; set; } public string Unmatched { get; set; } = ""; }
    private class Money { public int Amount { get; set; } public string Currency { get; set; } = ""; }
    private class Order { public Money Price { get; set; } = new(); }
    private class OrderDto { public string Price { get; set; } = ""; }

    private sealed class SumProfile : MappingProfile
    {
        public SumProfile() => CreateMap<Pair, PairSum>().ConvertUsing(s => new PairSum { Total = s.A + s.B });
    }

    private sealed class PriceProfile : MappingProfile
    {
        public PriceProfile()
        {
            CreateMap<Money, string>().ConvertUsing(m => m.Amount + " " + m.Currency);
            CreateMap<Order, OrderDto>();
        }
    }

    private sealed class ExemptProfile : MappingProfile
    {
        public ExemptProfile() => CreateMap<Pair, PairWithExtra>().ConvertUsing(s => new PairWithExtra { Total = s.A });
    }

    [Fact]
    public void ConvertUsing_replaces_member_by_member_mapping()
    {
        var sum = new MappingConfiguration(new SumProfile()).CreateMapper().Map<PairSum>(new Pair { A = 2, B = 3 });

        sum.Total.Should().Be(5);
    }

    [Fact]
    public void ConvertUsing_applies_to_a_nested_member()
    {
        var order = new Order { Price = new Money { Amount = 10, Currency = "EUR" } };

        var dto = new MappingConfiguration(new PriceProfile()).CreateMapper().Map<OrderDto>(order);

        dto.Price.Should().Be("10 EUR");
    }

    [Fact]
    public void ConvertUsing_onto_an_existing_object_returns_the_converted_object_and_leaves_the_destination_as_it_was()
    {
        var existing = new PairSum { Total = 1 };

        var result = new MappingConfiguration(new SumProfile()).CreateMapper().Map(new Pair { A = 2, B = 3 }, existing);

        result.Should().NotBeSameAs(existing);
        result.Total.Should().Be(5);
        existing.Total.Should().Be(1);
    }

    [Fact]
    public void AssertConfigurationIsValid_exempts_a_ConvertUsing_pair()
    {
        var act = () => new MappingConfiguration(new ExemptProfile()).AssertConfigurationIsValid();

        act.Should().NotThrow();
    }
}
