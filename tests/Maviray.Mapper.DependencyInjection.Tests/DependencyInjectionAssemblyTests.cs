using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Mapper.DependencyInjection.Tests;

/// <summary>Pins the build settings of the Maviray.Mapper.DependencyInjection assembly that its users depend on.</summary>
public sealed class DependencyInjectionAssemblyTests
{
    // The package ships with Maviray.Mapper and Microsoft's DI abstractions only: see the dependency policy in README.md.
    [Fact]
    public void ReferencesOnlyTheRuntimeTheCoreAndTheDependencyInjectionAbstractions()
    {
        var runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

        var foreignReferences = typeof(MapperServiceCollectionExtensions).Assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => !File.Exists(Path.Combine(runtimeDirectory, name + ".dll")))
            .Order(StringComparer.Ordinal)
            .ToList();

        foreignReferences.Should().Equal("Maviray.Mapper", "Microsoft.Extensions.DependencyInjection.Abstractions");
    }
}
