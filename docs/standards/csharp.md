# C# standards

Target: .NET 11, C# 15. Nullable reference types and implicit usings are on everywhere.
`.editorconfig` enforces the mechanical rules. This page covers the choices behind them and
the ones a tool can't check.

## Files and types

- File-scoped namespaces, and the namespace matches the folder (enforced).
- One top-level type per file, and the file is named after the type. Exception: small records
  that belong only to one type (a request, a response, a settings record) may sit in that type's file.
- **`internal` by default.** Make a type `public` only when another assembly needs it: in
  practice, the module class, widget components and Abstractions contracts. Test projects
  can see internals.
- **`sealed` by default** for classes. Remove `sealed` only when you design for inheritance.

## Language choices

- `var` whenever the type is clear from the line.
- **Records** for data: DTOs, settings, entities, query results. Use `init` properties and
  `with` expressions instead of mutation.
- **Primary constructors** for DI services. Never reassign a captured parameter. If the
  constructor needs validation or logic, write a normal constructor.
- Collection expressions (`[]`, `[..a, ..b]`). Return `IReadOnlyList<T>` or
  `IReadOnlyCollection<T>`, not `List<T>` or `IEnumerable<T>` (a lazy `IEnumerable<T>`
  hides when the work happens).
- Pattern matching and switch expressions over `if`/`else` chains on types or values.
- Braces on every `if`, `for`, `foreach` and `while`, even for one line (enforced).
- `this.` only to resolve ambiguity (enforced).
- `!` (null-forgiving) needs a reason. If you can't explain it in a short comment, fix the
  nullability instead.

## Async

- Async all the way down. Never use `.Result`, `.Wait()` or `GetAwaiter().GetResult()`.
- Async methods end in `Async`. Test methods are the exception.
- Every async method that does I/O takes a `CancellationToken cancellationToken` as its last
  parameter and passes it on. Don't default it (`= default`) inside the app, only in public
  APIs in Abstractions.
- No `async void`. Blazor event handlers return `Task`.
- No `ConfigureAwait(false)`: ASP.NET Core has no synchronization context.

## Errors

- **Exceptions are for the unexpected**: bugs, a broken database connection, bad configuration.
- **Expected outcomes are return values**: validation failures, "not found", duplicates, a file
  that won't parse. Model them as a **C# union** (see the next section). Don't use a generic
  `Result<T>` wrapper or packages such as OneOf or FluentResults.
- An operation with no expected failure returns its value directly, not a union with one case.
- Catch only an exception you can handle meaningfully, or at a boundary (the widget renderer,
  a background job loop, an endpoint). Log it once, at the boundary. Never swallow an exception
  silently.
- Guard public API inputs with `ArgumentNullException.ThrowIfNull`,
  `ArgumentException.ThrowIfNullOrWhiteSpace` and similar.

## Unions for outcomes

A use case that can end in more than one expected way returns a union of those outcomes:

```csharp
internal sealed record Imported(int Count, int SkippedDuplicates);
internal sealed record InvalidFile(string Reason);
internal sealed record AccountNotFound(ulong AccountId);

internal union ImportTransactionsResult(Imported, InvalidFile, AccountNotFound);

internal sealed class ImportTransactions(IStorageManager storage, TimeProvider time)
{
    public async Task<ImportTransactionsResult> ImportAsync(ulong accountId, Stream file, CancellationToken cancellationToken)
    {
        if (!CsvStatementParser.TryParse(file, out var rows, out var error))
        {
            return new InvalidFile(error);      // converts implicitly to the union
        }
        ...
        return new Imported(inserted, skipped);
    }
}
```

The caller handles every case:

```csharp
_message = await importTransactions.ImportAsync(accountId, file, cancellationToken) switch
{
    Imported i => $"Imported {i.Count} transactions",
    InvalidFile f => $"That file couldn't be read: {f.Reason}",
    AccountNotFound => "That account no longer exists",
};
```

- **Name the union `<UseCase>Result`** and declare it, with its case records, in the use
  case's file. Name each case after the outcome: `Imported`, `InvalidFile`, `AccountNotFound`,
  not `Success`, `Error` or `Failure`.
- **Cases are `sealed record` classes**, so they carry the data the caller needs. Avoid struct
  cases: a union stores its value as an object, so value types get boxed.
- **Handle a union with a `switch` *expression* that lists every case, with no `_` discard arm**
  on a union this repo owns. A missing case is warning CS8509, which fails the build, so adding
  a case breaks every caller that doesn't handle it. That's the point of using a union.
  - **Don't use a `switch` *statement* or an `if`/`else` chain** to handle every case: the
    compiler doesn't check those for completeness. If each case needs several statements, have
    the switch expression call a method per case.
  - A `_` arm compiles without complaint and hides new cases, so review catches it rather than
    the build.
- An `is` check for a single case is fine when the caller only cares about that case, for
  example `if (result is Imported imported)` in a test.
- Cases shared across modules belong in `Backplane.Abstractions`. Keep that set small: for
  example, `ValidationFailed(IReadOnlyDictionary<string, string[]> Errors)` lets forms show
  field errors the same way everywhere. Otherwise, each use case declares its own cases.
- Exceptions still cover the unexpected. A union never has a case like `UnexpectedError(Exception)`.

## Dependency injection

- Register concrete classes. **Don't add an interface for a class that has one implementation.**
  Add an interface only at a real seam:
  - an external system (HTTP APIs, bank feeds, file storage)
  - a contract in `Backplane.Abstractions`
  - a real need for more than one implementation
- Use constructor injection only. Never resolve services from `IServiceProvider` in app code,
  except in factory code that must.
- Lifetimes: singleton for stateless services and caches, scoped for anything that holds a
  user or a request.

## Configuration

- Bind settings to a `sealed record` with `AddOptions<T>().BindConfiguration(...).ValidateDataAnnotations().ValidateOnStart()`.
  Bad configuration fails at startup, not on the first request.
- Never read `IConfiguration` directly in feature code.

## Time, money and identity

- **Never use `DateTime.Now` or `DateTime.UtcNow`.** Inject `TimeProvider`. Store and pass
  timestamps as UTC (`DateTimeOffset`, or `DateTime` with `Kind = Utc` where the database
  requires it). Convert to the user's time zone only for display.
- Use `DateOnly` for calendar dates that have no time, such as a transaction date or a bill
  due date.
- **Money is `decimal`, never `double` or `float`.** Keep the currency with the amount when
  more than one currency can appear.
- Round only for display, or at a boundary the domain defines (such as statement import), and
  say which rounding mode you use.

## Logging

- Inject `ILogger<T>`. Use message templates with named placeholders, never string
  interpolation: `logger.LogInformation("Imported {Count} transactions for {AccountId}", count, id)`.
- Use the `[LoggerMessage]` source generator on hot paths, such as per-row or per-request loops.
- Never log secrets, tokens, connection strings, full SQL result sets or personal financial
  records. Identifiers and counts are fine.

## Comments

- Comments explain *why*, never *what*. If a comment narrates the code, rename things until it's
  unnecessary.
- XML doc comments only on public contracts in `Backplane.Abstractions`.
- No commented-out code. Git remembers.
- `TODO` comments must reference an issue: `// TODO(#42): ...`.

## Suppressing a rule

Suppress a warning only with `#pragma warning disable XXXX // reason` around the smallest
possible scope, or with `[SuppressMessage(..., Justification = "...")]`. Never add a blanket
`NoWarn` to a project file.
