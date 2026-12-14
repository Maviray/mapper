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

Add the feed once, with your token:

```bash
dotnet nuget add source https://nuget.pkg.github.com/Maviray/index.json \
  --name maviray --username <github-user> --password <token>
```

On Linux and macOS, also add `--store-password-in-clear-text`, because those platforms can't encrypt the stored
token. Then add the packages:

```bash
dotnet add package Maviray.Mapper
dotnet add package Maviray.Mapper.DependencyInjection
```

## In a repository with package source mapping

A repository whose `nuget.config` clears the sources, or maps packages to sources, won't look on the new feed by
itself. Restore then fails with NU1100 for the Maviray packages. Add the feed to that `nuget.config`, and map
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

- **Keep the token out of this file.** The developer machine has it from `dotnet nuget add source`. Add the feed under
  the same name, `maviray`, so that the stored credentials apply.
- **On CI:** supply the credentials from a secret, for example with
  `dotnet nuget update source maviray --username <github-user> --password <token> --store-password-in-clear-text`
  before the restore. The token needs `read:packages`. On GitHub Actions, a workflow's `GITHUB_TOKEN` can read the
  packages only if the package grants the workflow's repository access in its package settings.
