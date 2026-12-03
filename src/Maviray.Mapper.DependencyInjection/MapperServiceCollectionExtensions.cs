using System.Reflection;
using Maviray.Mapper;

// The extension methods live in Microsoft's namespace, so AddMapper appears wherever IServiceCollection does.
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers Maviray.Mapper in an <see cref="IServiceCollection"/>.</summary>
public static class MapperServiceCollectionExtensions
{
    /// <summary>
    /// Finds the mapping profiles in <paramref name="assemblies"/>, builds and checks the configuration, and registers
    /// the <see cref="MappingConfiguration"/> and its <see cref="IObjectMapper"/> as singletons.
    /// </summary>
    /// <remarks>
    /// The configuration is built and checked with <see cref="MappingConfiguration.AssertConfigurationIsValid"/> inside
    /// this call, so an invalid map fails while the application starts, not on its first request. Profiles are found as
    /// <see cref="MappingConfiguration.FromAssemblies"/> finds them. To set <see cref="MappingConfiguration.MaxDepth"/>,
    /// to pass profiles directly, or to skip the check, build the configuration yourself and call
    /// <see cref="AddMapper(IServiceCollection, MappingConfiguration)"/>.
    /// </remarks>
    /// <param name="services">The service collection to register the mapper in.</param>
    /// <param name="assemblies">The assemblies to scan for <see cref="MappingProfile"/> subclasses.</param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="assemblies"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="assemblies"/> is empty.</exception>
    /// <exception cref="InvalidOperationException">
    /// An <see cref="IObjectMapper"/> is already registered, the assemblies hold no mapping profile, or the
    /// configuration is invalid.
    /// </exception>
    public static IServiceCollection AddMapper(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);

        if (assemblies.Length == 0)
        {
            throw new ArgumentException("Pass at least one assembly that holds mapping profiles.", nameof(assemblies));
        }

        ThrowIfMapperRegistered(services);

        if (!assemblies.Where(assembly => assembly != null).SelectMany(GetLoadableTypes).Any(IsProfileType))
        {
            throw new InvalidOperationException(
                "The assemblies hold no mapping profile. To map by member names only, pass new MappingConfiguration() " +
                "to AddMapper.");
        }

        var configuration = MappingConfiguration.FromAssemblies(assemblies);
        configuration.AssertConfigurationIsValid();

        return Register(services, configuration);
    }

    /// <summary>
    /// Registers <paramref name="configuration"/>, as it is given, and its <see cref="IObjectMapper"/> as singletons.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Use this overload to set <see cref="MappingConfiguration.MaxDepth"/>, to pass profiles directly or with
    /// constructor arguments, or to skip the check. It doesn't call
    /// <see cref="MappingConfiguration.AssertConfigurationIsValid"/>; call it yourself before this method if you want the
    /// check.
    /// </para>
    /// <para>
    /// The mapper is created inside this call, so set <see cref="MappingConfiguration.MaxDepth"/> before it. A later
    /// change has no effect on the registered mapper.
    /// </para>
    /// </remarks>
    /// <param name="services">The service collection to register the mapper in.</param>
    /// <param name="configuration">The configuration to register.</param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="configuration"/> is null.</exception>
    /// <exception cref="InvalidOperationException">An <see cref="IObjectMapper"/> is already registered.</exception>
    public static IServiceCollection AddMapper(this IServiceCollection services, MappingConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        ThrowIfMapperRegistered(services);

        return Register(services, configuration);
    }

    private static IServiceCollection Register(IServiceCollection services, MappingConfiguration configuration)
    {
        services.AddSingleton(configuration);
        services.AddSingleton(configuration.CreateMapper());
        return services;
    }

    // Only a registration without a service key counts: a keyed IObjectMapper is the application's own business.
    private static void ThrowIfMapperRegistered(IServiceCollection services)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IObjectMapper) && !descriptor.IsKeyedService))
        {
            throw new InvalidOperationException("An IObjectMapper is already registered. Call AddMapper once.");
        }
    }

    // The rule MappingConfiguration.FromAssemblies applies. The core exposes no count of profiles, and this package
    // works with any core of its version or later, so it checks through public reflection rather than the core's
    // internals.
    private static bool IsProfileType(Type type)
        => type is { IsAbstract: false, ContainsGenericParameters: false }
            && typeof(MappingProfile).IsAssignableFrom(type)
            && type.GetConstructor(Type.EmptyTypes) != null;

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>();
        }
    }
}
