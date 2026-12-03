using System.Collections.ObjectModel;
using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>Mapping onto a destination that already exists.</summary>
public class ExistingDestinationTests
{
    private class Item { public int Id { get; set; } public string Name { get; set; } = ""; }
    private class ItemDto { public int Id { get; set; } public string Name { get; set; } = ""; public string Extra { get; set; } = ""; }

    // Takes one item, and throws on any further Add.
    private sealed class OneItemCollection : Collection<int>
    {
        protected override void InsertItem(int index, int item)
        {
            if (Count == 1)
            {
                throw new InvalidOperationException("second add");
            }

            base.InsertItem(index, item);
        }
    }

    private sealed class CheckedItem
    {
        public CheckedItem(int id) => Id = id >= 0 ? id : throw new ArgumentOutOfRangeException(nameof(id));

        public int Id { get; }
    }

    private sealed class ItemProfile : MappingProfile
    {
        public ItemProfile() => CreateMap<Item, ItemDto>();
    }

    private static IObjectMapper Mapper() => new MappingConfiguration(new ItemProfile()).CreateMapper();

    private static List<Item> TwoItems() => [new Item { Id = 1 }, new Item { Id = 2 }];

    [Fact]
    public void Map_onto_an_existing_object_overwrites_its_members_and_returns_it()
    {
        var existing = new ItemDto { Id = 1, Name = "old", Extra = "keep" };

        var result = Mapper().Map(new Item { Id = 2, Name = "new" }, existing);

        result.Should().BeSameAs(existing);
        existing.Id.Should().Be(2);
        existing.Name.Should().Be("new");
        existing.Extra.Should().Be("keep");
    }

    [Fact]
    public void Map_of_a_null_source_onto_an_existing_object_returns_it_unchanged()
    {
        var existing = new ItemDto { Id = 1, Name = "old" };

        var result = Mapper().Map<Item?, ItemDto>(null, existing);

        result.Should().BeSameAs(existing);
        existing.Id.Should().Be(1);
        existing.Name.Should().Be("old");
    }

    [Fact]
    public void Map_onto_an_existing_list_fills_it()
    {
        var existing = new List<ItemDto> { new() { Id = 99 } };

        var result = Mapper().Map(TwoItems(), existing);

        result.Should().BeSameAs(existing);
        existing.Select(item => item.Id).Should().Equal(1, 2);
    }

    [Fact]
    public void Map_onto_an_existing_array_returns_a_new_array()
    {
        var existing = new ItemDto[1];

        var result = Mapper().Map(TwoItems(), existing);

        result.Should().NotBeSameAs(existing);
        result.Select(item => item.Id).Should().Equal(1, 2);
        existing[0].Should().BeNull();
    }

    [Fact]
    public void Map_onto_a_read_only_collection_returns_a_new_list()
    {
        IList<ItemDto> existing = new ReadOnlyCollection<ItemDto>([new ItemDto { Id = 99 }]);

        var result = Mapper().Map(TwoItems(), existing);

        result.Should().NotBeSameAs(existing);
        result.Select(item => item.Id).Should().Equal(1, 2);
        existing.Single().Id.Should().Be(99);
    }

    [Fact]
    public void Map_onto_an_existing_list_leaves_it_unchanged_when_an_element_fails_to_map()
    {
        var mapper = new MappingConfiguration().CreateMapper();
        var existing = new List<CheckedItem> { new(1) };

        var act = () => mapper.Map(new List<Item> { new() { Id = 2 }, new() { Id = -1 } }, existing);

        act.Should().Throw<ArgumentOutOfRangeException>();
        existing.Should().ContainSingle().Which.Id.Should().Be(1);
    }

    [Fact]
    public void Map_onto_an_existing_collection_whose_Add_throws_leaves_it_cleared_and_partly_filled()
    {
        var mapper = new MappingConfiguration().CreateMapper();
        var existing = new OneItemCollection { 7 };

        var act = () => mapper.Map(new List<int> { 1, 2 }, existing);

        act.Should().Throw<InvalidOperationException>().WithMessage("second add");
        existing.Should().Equal(1);
    }
}
