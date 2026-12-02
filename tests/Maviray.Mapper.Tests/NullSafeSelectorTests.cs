using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>How <c>MapFrom</c> selectors behave when a link in a member chain is null.</summary>
public class NullSafeSelectorTests
{
    private class Customer
    {
        public Address? Address { get; set; }
        public string? Nickname { get; set; }
        public bool HasAddress { get; set; }
        public List<Line> Lines { get; set; } = new();
    }

    private class Address { public string City { get; set; } = ""; }
    private class Line { public Product? Product { get; set; } }
    private class Product { public string Name { get; set; } = ""; public decimal Price { get; set; } }

    private class CustomerDto
    {
        public string? City { get; set; }
        public List<string?> ProductNames { get; set; } = new();
        public decimal Total { get; set; }
        public bool OutsideBerlin { get; set; }
        public bool Eligible { get; set; }
    }

    private sealed class CityProfile : MappingProfile
    {
        public CityProfile() => CreateMap<Customer, CustomerDto>()
            .ForMember(d => d.City, o => o.MapFrom(s => s.Address!.City));
    }

    private sealed class ProductNamesProfile : MappingProfile
    {
        public ProductNamesProfile() => CreateMap<Customer, CustomerDto>()
            .ForMember(d => d.ProductNames, o => o.MapFrom(s => s.Lines.Select(l => l.Product!.Name).ToList()));
    }

    private sealed class TotalProfile : MappingProfile
    {
        public TotalProfile() => CreateMap<Customer, CustomerDto>()
            .ForMember(d => d.Total, o => o.MapFrom(s => s.Lines.Sum(l => l.Product!.Price)));
    }

    private sealed class ConditionalFallbackProfile : MappingProfile
    {
        public ConditionalFallbackProfile() => CreateMap<Customer, CustomerDto>()
            .ForMember(d => d.City, o => o.MapFrom(s => s.Address == null ? "n/a" : s.Address.City));
    }

    private sealed class TrueBranchProfile : MappingProfile
    {
        public TrueBranchProfile() => CreateMap<Customer, CustomerDto>()
            .ForMember(d => d.City, o => o.MapFrom(s => s.Address != null ? s.Address.City : "n/a"));
    }

    private sealed class CoalesceRightProfile : MappingProfile
    {
        public CoalesceRightProfile() => CreateMap<Customer, CustomerDto>()
            .ForMember(d => d.City, o => o.MapFrom(s => s.Nickname ?? s.Address!.City));
    }

    private sealed class LogicalOrProfile : MappingProfile
    {
        public LogicalOrProfile() => CreateMap<Customer, CustomerDto>()
            .ForMember(d => d.Eligible, o => o.MapFrom(s => s.HasAddress || s.Address!.City == "Berlin"));
    }

    private sealed class CoalesceFallbackProfile : MappingProfile
    {
        public CoalesceFallbackProfile() => CreateMap<Customer, CustomerDto>()
            .ForMember(d => d.City, o => o.MapFrom(s => s.Address!.City ?? "n/a"));
    }

    private sealed class LogicalAndProfile : MappingProfile
    {
        public LogicalAndProfile() => CreateMap<Customer, CustomerDto>()
            .ForMember(d => d.OutsideBerlin, o => o.MapFrom(s => !(s.HasAddress && s.Address!.City == "Berlin")));
    }

    private static IObjectMapper Mapper(MappingProfile profile) => new MappingConfiguration(profile).CreateMapper();

    private static Customer WithLines(params Product?[] products)
        => new() { Lines = products.Select(product => new Line { Product = product }).ToList() };

    [Fact]
    public void MapFrom_yields_null_when_a_link_in_the_chain_is_null()
    {
        var mapper = Mapper(new CityProfile());

        mapper.Map<CustomerDto>(new Customer { Address = null }).City.Should().BeNull();
        mapper.Map<CustomerDto>(new Customer { Address = new Address { City = "Berlin" } }).City.Should().Be("Berlin");
    }

    [Fact]
    public void MapFrom_guards_a_chain_inside_a_nested_lambda()
    {
        var dto = Mapper(new ProductNamesProfile()).Map<CustomerDto>(WithLines(new Product { Name = "a" }, null));

        dto.ProductNames.Should().Equal("a", null);
    }

    [Fact]
    public void MapFrom_gives_the_default_for_a_value_type_inside_a_nested_lambda()
    {
        var dto = Mapper(new TotalProfile()).Map<CustomerDto>(WithLines(new Product { Price = 2.5m }, null));

        dto.Total.Should().Be(2.5m);
    }

    [Fact]
    public void MapFrom_keeps_a_conditional_fallback()
    {
        var mapper = Mapper(new ConditionalFallbackProfile());

        mapper.Map<CustomerDto>(new Customer { Address = null }).City.Should().Be("n/a");
        mapper.Map<CustomerDto>(new Customer { Address = new Address { City = "Berlin" } }).City.Should().Be("Berlin");
    }

    [Fact]
    public void MapFrom_keeps_a_conditional_fallback_when_the_chain_is_in_the_true_branch()
    {
        var dto = Mapper(new TrueBranchProfile()).Map<CustomerDto>(new Customer { Address = null });

        dto.City.Should().Be("n/a");
    }

    [Fact]
    public void MapFrom_keeps_the_left_value_when_the_right_operand_of_a_coalesce_has_a_null_link()
    {
        var dto = Mapper(new CoalesceRightProfile()).Map<CustomerDto>(new Customer { Nickname = "x", Address = null });

        dto.City.Should().Be("x");
    }

    [Fact]
    public void MapFrom_guards_the_right_operand_of_a_logical_or()
    {
        var dto = Mapper(new LogicalOrProfile()).Map<CustomerDto>(new Customer { HasAddress = true, Address = null });

        dto.Eligible.Should().BeTrue();
    }

    [Fact]
    public void MapFrom_keeps_a_coalesce_fallback()
    {
        var dto = Mapper(new CoalesceFallbackProfile()).Map<CustomerDto>(new Customer { Address = null });

        dto.City.Should().Be("n/a");
    }

    [Fact]
    public void MapFrom_guards_the_right_operand_of_a_logical_and()
    {
        var dto = Mapper(new LogicalAndProfile()).Map<CustomerDto>(new Customer { HasAddress = true, Address = null });

        dto.OutsideBerlin.Should().BeTrue();
    }
}
