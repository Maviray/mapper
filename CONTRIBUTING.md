# Contributing to Maviray.Mapper

Thank you for helping. Issues and pull requests are both welcome.

## Before you start

- **Contributions are licensed under the MIT License.** Maviray.Mapper is open source under the [MIT License](LICENSE). By opening a pull request you agree that your contribution is licensed under the same terms, and you confirm that you have the right to contribute it.
- **Discuss larger changes first.** Open an issue so we can agree on the approach before you write code.

## Reporting issues

Report a bug with the smallest example that shows it:

- the code that reproduces it;
- what you expected, and what happened instead;
- the Maviray.Mapper version, the .NET version and the operating system.

Use synthetic data only, never real customer data.

## Branches and releases

- `develop` is the integration branch. `main` holds released versions only.
- Releases follow semantic versioning and are tagged `vX.Y.Z`. [Versions and packages](docs/versions-and-packages.md) explains how versions are calculated and how packages are published.

## Pull requests

- **Branch from `develop` and target `develop`.**
- **Every pull request is built and tested.** The *Build* check runs automatically. If this is your first contribution, the run waits until the maintainer approves it.
- **The maintainer approves every merge.** Merging into `develop` or `main` needs the maintainer's approval.
- **Sign your commits.** `develop` and `main` accept only signed commits, which GitHub marks as *Verified*.
- **Write the failing test first,** then the code that makes it pass. A change in behaviour needs a test that pins it.
- **Keep it focused.** Make one change per pull request, and put unrelated fixes in their own.
- **One type per file.** Each class, record, struct, enum and interface lives in its own file, named after the type. Don't use partial classes.
- **Ask before adding a runtime dependency.** Every package the library references becomes a dependency of every application that uses it. Packages used only by tests are fine.
- **Keep the Claude Code skill in step.** A change to the public API or to documented behaviour updates the skill in [plugins/maviray-mapper](plugins/maviray-mapper) in the same pull request. The review of the whole branch checks that the skill still matches the code.

## Test data

- Test data is synthetic. Never commit real customer data.
- Third-party files committed as test data, such as fonts, images or sample documents, must carry an open licence, with the licence file next to them.
