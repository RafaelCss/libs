# Contributing

Issues and pull requests are welcome.

## Before opening a pull request

1. Discuss larger changes in an issue first.
2. Add or update tests in `tests/Nucleo.Libs.Tests`. They run on .NET 8 and .NET 10:
   ```
   dotnet test Nucleo.Libs.slnx
   ```
3. Add an entry under `Unreleased` in [CHANGELOG.md](CHANGELOG.md).
4. Document public members with XML comments. They become the IntelliSense of the packages.

## Guidelines

- Keep packages generic: nothing specific to one application.
- Keep contracts apart from implementations (`Nucleo.Repository` vs `Nucleo.Repository.EntityFrameworkCore`),
  so the domain layer does not depend on infrastructure.
- Avoid new dependencies. A feature that needs one goes into its own package, as `Nucleo.Mediator.FluentValidation` does.

## Releasing (maintainers)

All packages share one version, set by the tag.

1. Move the `Unreleased` entries in `CHANGELOG.md` to the new version.
2. Tag and push:
   ```
   git tag v2.1.0
   git push origin v2.1.0
   ```
3. The workflow tests, packs, and publishes to nuget.org and GitHub Packages, then creates a GitHub release.

Versions follow [SemVer](https://semver.org). Adding a member to a public interface is a breaking change
(major), because it breaks anyone who implements it. A published version can never be replaced.

nuget.org publishing uses [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing),
so no long-lived API key is stored. It needs:

- a Trusted Publishing policy on nuget.org: repository owner `RafaelCss`, repository `libs`, workflow file
  `publish.yml`, no environment;
- the `NUGET_USER` repository secret, holding the nuget.org profile name (not the email address).

`pack.ps1 -Publish` remains as a manual fallback with an API key.
