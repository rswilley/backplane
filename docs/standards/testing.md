# Testing standards

## Stack

| Purpose | Tool |
|---|---|
| Test framework | **xUnit v3** |
| Assertions | xUnit's built-in `Assert` |
| Substitutes | **NSubstitute** |
| Database | **Testcontainers** (MySQL 8), with each module's migrations applied by the same runner the host uses (no Flyway) |
| Time | `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`) |
| Blazor components | bUnit |
| Host end to end | `WebApplicationFactory` with a test authentication handler |

## What to test

- Every acceptance criterion in the issue has at least one test that would fail without the change.
- Every case of a use case's result union has at least one test that produces it.
- **Bug fixes start with a failing test** that reproduces the bug.
- Test behaviour through the public surface of the slice (the use-case class, the component),
  not private helpers.
- Pure logic (parsers, calculations, rules) gets fast unit tests with `[Theory]` cases covering
  the edges: empty input, boundaries, rounding, negative amounts.
- **SQL is always tested against real MySQL.** Every `IQuery<T>` and every use case that writes
  gets an integration test. Never substitute `IStorageManager` or the queries. A mock can't
  tell you whether the SQL is valid.
- Don't test the framework (that DI resolves, that Blazor renders a parameter).

## When to use NSubstitute

Substitute at **seams you own**:

- interfaces for external systems (`IBankFeedClient`, an HTTP API client)
- contracts from `Backplane.Abstractions`, when testing a module or the host in isolation

Don't substitute:

- types you don't own (`HttpClient`, `IStorageManager`, `ILogger`). For `HttpClient`, use a fake
  `HttpMessageHandler`. For `ILogger<T>`, use `NullLogger<T>.Instance`.
- concrete classes. If you need to, the design is asking for a seam, or the test should use
  the real class.
- time. Use `FakeTimeProvider`.

Prefer checking outcomes (a return value, rows in the database) over `Received()` call checks.
Use `Received()` only when the call itself is the behaviour, such as "the email was sent".

## Layout and naming

- One test project per production project: `tests/<Project>.Tests`. Folders mirror the
  production project (`Features/Items/Import/ImportItemsTests.cs`).
- Integration tests sit in the same project, in classes that use the shared MySQL fixture from
  `Backplane.Testing` (it starts MySQL and runs the module's embedded migrations through the
  migration runner), and are marked `[Trait("Category", "Integration")]`.
- The test class is named `<ClassUnderTest>Tests`.
- Test methods are named **`Method_Scenario_ExpectedResult`**:
  `ImportAsync_WhenRowIsDuplicate_SkipsRowAndReportsIt`.
- Use Arrange / Act / Assert, with a blank line between the sections. No comments needed.

## Writing tests

- One behaviour per test. Several asserts are fine if they describe the same outcome.
- No logic in tests: no loops or conditionals. Use `[Theory]` with `[InlineData]` or `[MemberData]`.
- Integration tests don't depend on each other or on run order. Each test creates its own data,
  with unique values, so tests can share a database container.
- Pass `TestContext.Current.CancellationToken` to async calls.
- Build test data with small builder methods in the test class, or in `Backplane.Testing` once
  several projects need them. Avoid large shared fixtures that hide what a test depends on.
- No `Thread.Sleep` or `Task.Delay` to wait for something. Use `FakeTimeProvider`, or wait on the
  real signal.

## Running

```bash
dotnet test                                                # everything; integration tests need Docker
dotnet test -- --filter-not-trait "Category=Integration"   # fast unit tests only
```

Tests run on Microsoft Testing Platform (set in `global.json`), which .NET 10 and later require for
xUnit v3. Filters use xUnit's options (`--filter-trait`, `--filter-method`, ...), not the old
VSTest `--filter` syntax.

CI runs everything, and a pull request can't merge with a failing or skipped test. If a test
is flaky, fix it, or quarantine it with `Skip = "#<issue>"` pointing to an open issue.
