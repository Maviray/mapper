using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>What <c>Map</c> gives for a null source.</summary>
public class NullSourceTests
{
    private class Item { public int Id { get; set; } }
    private class ItemDto { public int Id { get; set; } }

    private sealed class ItemProfile : MappingProfile
    {
        public ItemProfile() => CreateMap<Item, ItemDto>();
    }

    [Fact]
    public void Map_of_a_null_source_gives_null_or_the_default()
    {
        var mapper = new MappingConfiguration(new ItemProfile()).CreateMapper();

        mapper.Map<ItemDto>(null).Should().BeNull();
        mapper.Map<Item?, ItemDto>(null).Should().BeNull();
        mapper.Map<int>(null).Should().Be(0);
    }

    [Fact]
    public void Map_with_options_of_a_null_source_gives_null_or_the_default()
    {
        var mapper = new MappingConfiguration(new ItemProfile()).CreateMapper();

        mapper.Map<ItemDto>(null, options => options.Items["k"] = "v").Should().BeNull();
        mapper.Map<int>(null, options => { }).Should().Be(0);
        mapper.Map<Item?, ItemDto>(null, options => { }).Should().BeNull();
    }

    [Fact]
    public void Map_onto_a_destination_with_options_of_a_null_source_returns_the_destination_unchanged()
    {
        var mapper = new MappingConfiguration(new ItemProfile()).CreateMapper();
        var existing = new ItemDto { Id = 7 };

        mapper.Map<Item?, ItemDto>(null, existing, options => { }).Should().BeSameAs(existing);
        existing.Id.Should().Be(7);
    }

    [Fact]
    public void Non_generic_Map_of_a_null_source_gives_null()
    {
        var mapper = new MappingConfiguration(new ItemProfile()).CreateMapper();

        mapper.Map(null, typeof(Item), typeof(ItemDto)).Should().BeNull();
    }
}
