using System.Reflection;

namespace Maviray.Mapper.Tests;

/// <summary>Pins the build settings of the Maviray.Mapper assembly that its users depend on.</summary>
public sealed class LibraryAssemblyTests
{
    private static readonly Assembly LibraryAssembly = Assembly.Load("Maviray.Mapper");

    // The package ships with nothing beyond the .NET runtime: see the dependency policy in README.md.
    [Fact]
    public void ReferencesOnlyAssembliesShippedWithTheDotNetRuntime()
    {
        var runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

        var foreignReferences = LibraryAssembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => !File.Exists(Path.Combine(runtimeDirectory, name + ".dll")))
            .ToList();

        Assert.Empty(foreignReferences);
    }
}
