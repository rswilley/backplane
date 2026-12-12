# Coding standards

These standards apply to everyone who changes this repo: people and agents alike.
The reviewer agent checks pull requests against them (see [review-checklist.md](review-checklist.md)).

## How the standards are enforced

If a tool can enforce a rule, the tool enforces it. Prose covers only what needs judgment.

| Layer | Where | Fails the build? |
|---|---|---|
| Compiler, nullable, analyzers | `Directory.Build.props` | Yes: warnings are errors |
| Code style and naming | `.editorconfig` | Yes, for rules marked `:warning` |
| Formatting | `dotnet format --verify-no-changes` in CI | Yes |
| Module boundaries | `tests/Backplane.Architecture.Tests` | Yes |
| Judgment | The documents below | No: checked in review |

If a rule here could be enforced by a tool, propose doing that instead of adding more prose.

## Documents

- [csharp.md](csharp.md): language and style choices
- [architecture.md](architecture.md): projects, modules, widgets, vertical slices
- [data-access.md](data-access.md): ElementSql, SQL, MySQL, Flyway migrations
- [blazor.md](blazor.md): components, pages, widgets
- [testing.md](testing.md): xUnit, NSubstitute, integration tests
- [security.md](security.md): auth, secrets, SQL safety, the public repo
- [git-and-prs.md](git-and-prs.md): branches, commits, pull requests
- [review-checklist.md](review-checklist.md): what a review checks

## Principles

1. **Simple and direct over layered.** No abstraction until there is a second real use for it.
2. **Explicit over magic.** Hand-written SQL, explicit transactions, explicit DI registration.
3. **A module is self-contained.** Its code, SQL, migrations, pages and tests live together.
4. **Tests prove behaviour against real dependencies.** Prefer a real MySQL instance to a mock.
5. **Small changes.** One issue per pull request, with no drive-by refactors.

## Changing a standard

Open an issue labelled `standards`. A standard changes only in a pull request that updates
the document (and the config, if the rule is enforced) together. Agents never change standards
unless the issue asks them to.
