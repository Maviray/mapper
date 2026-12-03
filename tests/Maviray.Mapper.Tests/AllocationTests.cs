using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>
/// What one map allocates. The mapper creates each destination through the runtime's cached activator, not through
/// the reflection binder, which looks the constructor up again on every call.
/// </summary>
public class AllocationTests
{
    private sealed class FlatSource { public int X { get; set; } }
    private sealed class FlatTarget { public int X { get; set; } }

    private sealed class FlatProfile : MappingProfile
    {
        public FlatProfile() => CreateMap<FlatSource, FlatTarget>();
    }

    [Fact]
    public void Mapping_a_flat_object_creates_its_destination_without_binding_a_constructor()
    {
        var mapper = new MappingConfiguration(new FlatProfile()).CreateMapper();
        var source = new FlatSource { X = 1 };

        // Warm-up: fills the mapper's caches and the runtime's activator cache.
        for (var i = 0; i < 1_000; i++)
        {
            mapper.Map<FlatTarget>(source);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            mapper.Map<FlatTarget>(source);
        }

        var bytesPerMap = (GC.GetAllocatedBytesForCurrentThread() - before) / 1_000.0;

        // Binding the constructor on each call adds about 176 bytes to each map, which takes it to about 680.
        bytesPerMap.Should().BeLessThan(600);
    }
}
