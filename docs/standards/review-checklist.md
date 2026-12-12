# Review checklist

The reviewer agent works through this list for every pull request, and the maintainer can use
it too. CI already checks formatting, analyzers and tests, so a review doesn't repeat those.
It looks for what tools can't catch.

Mark each finding:
- **blocking:** must change before merge
- **suggestion:** worth doing, but the author may decline with a reason
- **question:** needs an answer, not necessarily a change

Report only real findings. Don't comment to say a check passed, and don't pad with style
preferences that the standards don't state.

## 1. Scope

- [ ] The PR does what its issue asks, all of it, and nothing more.
- [ ] Every acceptance criterion in the issue is met and covered by a test.
- [ ] No unrelated refactors, renames or reformatting.
- [ ] The size is reasonable (see [git-and-prs.md](git-and-prs.md)). If not, suggest how to split it.

## 2. Correctness

- [ ] The logic is right for edge cases: empty, null, zero, negative, boundaries, duplicates,
      concurrency.
- [ ] Money uses `decimal`, and rounding is deliberate. Time goes through `TimeProvider` and is
      stored in UTC.
- [ ] Async code passes `CancellationToken` and doesn't block. No `async void`.
- [ ] Errors: expected outcomes are returned as a union, and every call site handles every case
      with a switch expression (no `_` arm, no switch statement). Exceptions aren't swallowed,
      and logging happens once at a boundary.

## 3. Architecture

- [ ] Code sits in the right vertical slice. No new layers (repositories, services folders,
      dispatchers).
- [ ] Module boundaries hold: a module uses only Abstractions, and no module references another.
- [ ] No interface was added for a single implementation unless it is a real seam.
- [ ] Types are `internal` and `sealed` unless there's a reason.
- [ ] Components don't run SQL or business rules.

## 4. Data

- [ ] SQL is parameterized and lives in `IQuery<T>` classes.
- [ ] Writes use a unit of work, and `WasSuccessful = true` is set last.
- [ ] Migrations follow the naming rules, are backward compatible and are new files, not edits.
      Destructive changes are flagged.
- [ ] Queries that run often have a supporting index. Lists are paged.
- [ ] User-owned data is filtered by the authenticated user's id.

## 5. Security

- [ ] New pages and endpoints have the right authorization policy.
- [ ] No secrets, hostnames or credentials in code, config or tests.
- [ ] Untrusted input (forms, files, external HTTP) is validated on the server.
- [ ] Nothing sensitive is logged.
- [ ] Any change under `.github/` or to the standards was requested by the issue.

## 6. Tests

- [ ] Tests would fail without the change, and a bug fix includes a reproducing test.
- [ ] SQL is covered by integration tests against MySQL, not mocks.
- [ ] NSubstitute is used only at owned seams, and assertions check outcomes.
- [ ] Tests are independent, with no sleeps and no order dependence.

## 7. Readability

- [ ] Names say what things are and do. Comments explain why, not what.
- [ ] No dead code, commented-out code, or `TODO` without an issue number.
- [ ] A UI change handles the loading, empty and error states and uses theme variables.

## Verdict

End the review with one of:
- **Ready for maintainer review:** no blocking findings.
- **Changes requested:** lists the blocking findings, numbered, so the implementer can address
  each one.
