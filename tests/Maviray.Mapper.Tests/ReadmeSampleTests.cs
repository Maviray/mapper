using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>
/// The README's usage sample. The README copies the profile and the lines between the markers in the test, so the
/// sample is known to compile and to map as the README says.
/// </summary>
public class ReadmeSampleTests
{
    private class Customer { public string Name { get; set; } = ""; public Address? Address { get; set; } }
    private class Address { public string City { get; set; } = ""; }
    private class OrderLine { public string Product { get; set; } = ""; public int Quantity { get; set; } }
    private class OrderLineDto { public string Product { get; set; } = ""; public int Quantity { get; set; } }
    private record OrderSummary(int Id, string Reference);

    private class Order
    {
        public int Number { get; set; }
        public Customer Customer { get; set; } = new();
        public List<OrderLine> Lines { get; set; } = [];
    }

    private class OrderDto
    {
        public string CustomerName { get; set; } = "";
        public string? City { get; set; }
        public List<OrderLineDto> Lines { get; set; } = [];
        public string? Currency { get; set; }
        public string? InternalNote { get; set; }
    }

    public sealed class OrderProfile : MappingProfile
    {
        public OrderProfile()
        {
            CreateMap<Order, OrderDto>()
                .ForMember(dto => dto.CustomerName, member => member.MapFrom(order => order.Customer.Name))
                .ForMember(dto => dto.City, member => member.MapFrom(order => order.Customer.Address!.City))
                .ForMember(dto => dto.Currency, member => member.MapFrom((order, context) => context.Items["currency"]))
                .ForMember(dto => dto.InternalNote, member => member.Ignore());

            CreateMap<OrderLine, OrderLineDto>().ReverseMap();

            // OrderSummary is a record: OrderSummary(int Id, string Reference)
            CreateMap<Order, OrderSummary>()
                .ForCtorParam("id", parameter => parameter.MapFrom(order => order.Number))
                .ForCtorParam("reference", parameter => parameter.MapFrom(order => "ORD-" + order.Number));
        }
    }

    [Fact]
    public void The_README_sample_maps_as_the_README_says()
    {
        var order = new Order
        {
            Number = 42,
            Customer = new Customer { Name = "Ada", Address = null },
            Lines = [new OrderLine { Product = "Pen", Quantity = 2 }],
        };

        // README sample: start
        var configuration = new MappingConfiguration(new OrderProfile());
        configuration.AssertConfigurationIsValid();          // throws if a destination member is left unmapped
        IObjectMapper mapper = configuration.CreateMapper(); // create it once, at startup

        OrderDto dto = mapper.Map<OrderDto>(order, options => options.Items["currency"] = "EUR");
        OrderSummary summary = mapper.Map<OrderSummary>(order);
        // README sample: end

        dto.CustomerName.Should().Be("Ada");
        dto.City.Should().BeNull();
        dto.Currency.Should().Be("EUR");
        dto.Lines.Should().ContainSingle().Which.Quantity.Should().Be(2);
        summary.Should().Be(new OrderSummary(42, "ORD-42"));
    }
}
