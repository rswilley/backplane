# Git and pull request standards

## Branches

- `main` is always deployable. Every merge to `main` deploys to production.
- No direct pushes to `main`. Every change goes through a pull request.
- Branch names:
  - `agent/<issue>-<slug>` for agent work, for example `agent/42-csv-import`
  - `feat/<issue>-<slug>`, `fix/<issue>-<slug>`, `chore/<slug>` for human work

## Commits

- Use [Conventional Commits](https://www.conventionalcommits.org/): `type(scope): summary`.
  - types: `feat`, `fix`, `refactor`, `test`, `docs`, `chore`, `build`, `ci`, `perf`
  - scope: the module id or area: `host`, `abstractions`, `bookmarks`, `rss`, `factory`, `docs`
  - Example: `feat(rss): show each item's publish date`
- The summary is in the imperative mood, lowercase, with no period, and under 72 characters.
- Pull requests are **squash-merged**, so the PR title becomes the commit on `main`. It must
  follow the same format. Commits inside a branch can be informal.

## Pull requests

- **One issue per pull request.** The description starts with `Closes #<issue>`.
- **Keep it small:** aim for under ~400 changed lines, not counting migrations, generated files
  and test data. If it's bigger, split the issue.
- **No drive-by changes.** Don't refactor, rename or reformat code the issue doesn't need. If you
  find something worth fixing, open an issue for it.
- The description covers:
  - **What and why:** a few sentences, linking the issue for the full context
  - **How it was verified:** the tests added, and any manual check
  - **Risk:** migrations (and whether they're destructive), config changes, new dependencies
  - **Screenshots** for UI changes
- Draft pull requests are for work in progress. Mark it ready only when CI passes.

## Merging

A pull request merges when:

1. CI passes: build, format, analyzers, unit and integration tests, architecture tests.
2. The reviewer agent's verdict is "Ready for maintainer review" (`review:passed`), or the
   remaining findings are explained in the PR (see [factory.md](../factory.md)).
3. **The maintainer approves it.** Only the maintainer merges, and agents never approve or merge.

After merging, the branch is deleted automatically.
