# Installing the packages

## The packages

| Package | When |
| --- | --- |
| `Maviray.Mapper` | Always. It references nothing but the .NET base class library |
| `Maviray.Mapper.DependencyInjection` (from 0.3.0) | When the project uses Microsoft's dependency injection. It brings `Maviray.Mapper` with it |

Both target `net10.0`. A project on an earlier .NET can't use them.

## The feed

The packages are published to GitHub Packages, in the Maviray organisation's feed:

```text
https://nuget.pkg.github.com/Maviray/index.json
```

**A token is needed even though the packages are public.** GitHub Packages asks for a GitHub login: use a personal
access token (classic) with the `read:packages` scope.

## On a developer machine

Add the feed once, with your token, to your user-level NuGet config:

```bash
dotnet nuget add source https://nuget.pkg.github.com/Maviray/index.json \
  --name maviray --username <github-user> --password <token> --configfile <user-level NuGet.Config>
```

- **The user-level config** is `%APPDATA%\NuGet\NuGet.Config` on Windows, and `~/.nuget/NuGet/NuGet.Config` on
  Linux and macOS. Naming it keeps the token out of any repository, and avoids a clash with a repository whose
  `nuget.config` already lists `maviray`.
- **On Linux and macOS,** also add `--store-password-in-clear-text`, because those platforms can't encrypt the
  stored token.

Then add the packages. `dotnet add package` restores, so in a repository with package source mapping, set up its
`nuget.config` first (next section).

```bash
dotnet add package Maviray.Mapper
dotnet add package Maviray.Mapper.DependencyInjection
```

- **The version:** without `--version`, `dotnet add package` takes the latest release. The releases, with what
  each one changed, are at https://github.com/Maviray/mapper/releases.
- **With central package management,** the versions go in `Directory.Packages.props`, as
  `<PackageVersion Include="Maviray.Mapper" Version="…" />`, and the project references the packages without one.

## In a repository with package source mapping

A repository whose `nuget.config` clears the sources, or maps packages to sources, won't look on the new feed by
itself. Restore then fails for the Maviray packages with NU1101 (no source has the package) or NU1100 (no mapped
source covers it). Add the feed to that `nuget.config`, and map
`Maviray.*` to it:

```xml
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
    <add key="maviray" value="https://nuget.pkg.github.com/Maviray/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
    <packageSource key="maviray">
      <package pattern="Maviray.*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
```

- **Keep the token out of this file.** A developer machine has it in the user-level config, from
  `dotnet nuget add source` above. Credentials are matched by the source's name, so use the same name, `maviray`.
- **On CI:** supply the credentials from a secret, for example with
  `dotnet nuget update source maviray --username <github-user> --password <token> --store-password-in-clear-text`
  before the restore. The token needs `read:packages`. On GitHub Actions, a workflow's `GITHUB_TOKEN` can read the
  packages only if the package grants the workflow's repository access in its package settings.
