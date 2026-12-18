# Contributing

Issues and pull requests are welcome.

## Before opening a pull request

1. Discuss larger changes in an issue first.
2. Add or update tests in `tests/Nucleo.Libs.Tests`. They run on .NET 8 and .NET 10:
   ```
   dotnet test Nucleo.Libs.slnx
   ```
3. Document public members with XML comments. They become the IntelliSense of the packages.
4. Write commit messages (or the PR title, when squash-merging) as [Conventional Commits](https://www.conventionalcommits.org).
   They decide the next version and become the changelog:

   | Prefix | Release | Example |
   |---|---|---|
   | `fix:` | patch (2.0.0 → 2.0.1) | `fix: ExistsAsync with composite keys` |
   | `feat:` | minor (2.0.0 → 2.1.0) | `feat: add IStreamRequest` |
   | `feat!:` or a `BREAKING CHANGE:` footer | major (2.0.0 → 3.0.0) | `feat!: rename IRepository.Add to Insert` |
   | `docs:`, `test:`, `chore:`, `ci:`, `refactor:` | none | `docs: improve paging example` |

## Guidelines

- Keep packages generic: nothing specific to one application.
- Keep contracts apart from implementations (`Nucleo.Repository` vs `Nucleo.Repository.EntityFrameworkCore`),
  so the domain layer does not depend on infrastructure.
- Avoid new dependencies. A feature that needs one goes into its own package, as `Nucleo.Mediator.FluentValidation` does.

## Releasing (maintainers)

Releases are automated with [release-please](https://github.com/googleapis/release-please). All packages
share one version.

1. Merge or push `feat:`/`fix:` commits to `main`. After the tests pass, release-please opens or updates a
   pull request named `chore(main): release X.Y.Z` with the new version and the CHANGELOG entry.
2. Review that pull request and merge it when you want to release.
3. The workflow then creates the `vX.Y.Z` tag and GitHub release, and publishes the packages to nuget.org
   and GitHub Packages.

To force a specific version, add a `Release-As: 3.0.0` footer to a commit. For a pre-release, push a tag by
hand (`git tag v2.1.0-beta.1 && git push origin v2.1.0-beta.1`); it is published the same way.

Adding a member to a public interface is a breaking change (major), because it breaks anyone who implements
it. A published version can never be replaced.

### One-time setup

- nuget.org [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) policy:
  repository owner `RafaelCss`, repository `libs`, workflow file `publish.yml`, no environment.
- `NUGET_USER` repository secret, holding the nuget.org profile name (not the email address).
- *Settings → Actions → General → Workflow permissions*: enable **Allow GitHub Actions to create and approve
  pull requests**, so release-please can open its pull request.

`pack.ps1 -Publish` remains as a manual fallback with an API key.
