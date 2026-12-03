using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>A map declared for a base class or an interface is used for the types derived from it.</summary>
public class BaseTypeMapTests
{
    private class Animal { public string Name { get; set; } = ""; }
    private sealed class Dog : Animal { }
    private class AnimalDto { public string Kind { get; set; } = ""; }
    private interface INamed { string Name { get; } }
    private sealed class Person : INamed { public string Name { get; set; } = ""; }
    private class NamedDto { public string Label { get; set; } = ""; }

    private sealed class BaseTypeProfile : MappingProfile
    {
        public BaseTypeProfile()
        {
            CreateMap<Animal, AnimalDto>().ForMember(d => d.Kind, o => o.MapFrom(s => "from-base"));
            CreateMap<INamed, NamedDto>().ForMember(d => d.Label, o => o.MapFrom(s => "named:" + s.Name));
        }
    }

    private static IObjectMapper Mapper() => new MappingConfiguration(new BaseTypeProfile()).CreateMapper();

    [Fact]
    public void A_map_for_a_base_class_is_used_for_a_derived_type()
    {
        Mapper().Map<AnimalDto>(new Dog()).Kind.Should().Be("from-base");
    }

    [Fact]
    public void A_map_for_an_interface_is_used_for_an_implementation()
    {
        Mapper().Map<NamedDto>(new Person { Name = "x" }).Label.Should().Be("named:x");
    }
}
