# Dependency injection

The `Maviray.Mapper.DependencyInjection` package (from 0.3.0) adds two `AddMapper` overloads to `IServiceCollection`,
in the namespace `Microsoft.Extensions.DependencyInjection`. It depends only on `Maviray.Mapper` and Microsoft's
dependency-injection abstractions.

## `AddMapper(params Assembly[] assemblies)`

```csharp
services.AddMapper(typeof(OrderProfile).Assembly);
```

**What it does,** while the application starts:
1. finds the profiles in the assemblies, as `MappingConfiguration.FromAssemblies` does;
2. calls `AssertConfigurationIsValid()`, so an invalid map fails at startup, not on the first request;
3. registers the `MappingConfiguration` and its `IObjectMapper` as singletons.

**It throws:**
- **`ArgumentNullException`** for a `null` collection or a `null` array;
- **`ArgumentException`** when no assembly is passed;
- **`InvalidOperationException`** in these cases:
  - the assemblies hold no profile. Pass `new MappingConfiguration()` to the other overload to map by names only;
  - the configuration is invalid;
  - an `IObjectMapper` or a `MappingConfiguration` is already registered.
- **An exception thrown by a profile's constructor** reaches you as thrown.

## `AddMapper(MappingConfiguration configuration)`

Use it to set `MaxDepth`, to pass profiles that take constructor arguments, or to pass profiles directly.

```csharp
var configuration = MappingConfiguration.FromAssemblies(typeof(OrderProfile).Assembly);
configuration.MaxDepth = 32; // a category tree 20 levels deep; the default is 10, the highest 256
configuration.AssertConfigurationIsValid();
services.AddMapper(configuration);
```

- **It doesn't check the configuration.** Call `AssertConfigurationIsValid()` yourself, as above.
- **The mapper is created inside the call,** so set `MaxDepth` before it. A later change doesn't reach the registered
  mapper.
- **It throws** `ArgumentNullException` for a `null` argument, and `InvalidOperationException` when an `IObjectMapper`
  or a `MappingConfiguration` is already registered.

## The registration rules

- **Call `AddMapper` once.** A second call throws, and so does a call after you registered `IObjectMapper` yourself.
- **Don't register `MappingConfiguration` yourself (from 0.4.0).** `AddMapper` throws rather than silently replace
  yours. To use your configuration, pass it to `AddMapper(configuration)`. In 0.3.0, `AddMapper` registered its own
  next to yours, and the container returned its own.
- **Registrations with a service key don't count.** A keyed `IObjectMapper` or `MappingConfiguration` doesn't block
  `AddMapper`.
- **A failed `AddMapper` registers nothing.**
- **Inject `IObjectMapper`** where you map. It is thread-safe, and the same instance in every scope.

## The messages (from 0.4.0)

| Situation | Message starts with |
| --- | --- |
| `IObjectMapper` already registered | "An IObjectMapper is already registered." |
| `MappingConfiguration` already registered | "A MappingConfiguration is already registered." |
| No profile in the assemblies | "None of these assemblies holds a mapping profile:", followed by their names |
| Only `null` assemblies passed | "The assemblies passed to AddMapper are all null" |
| An invalid map | "Mapping configuration is invalid:" |
