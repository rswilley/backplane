# 0001: How a module gets a database and runs its migrations

Status: accepted (issue #15)

## Context

Backplane modules will come from NuGet packages. Two things in the standards did not hold once
that is true:

1. Abstractions was allowed to depend on ElementSql interfaces. Every module references
   Abstractions, so ElementSql would become a dependency of every module, including modules with
   no data.
2. Module migrations were registered in the AppHost's Flyway setup. A Flyway container that reads
   folders from this repository cannot see migrations shipped inside someone else's package.

## Options

- **A. Modules bring everything.** The host offers nothing. Rejected: simplest host, but every
  data module repeats the same connection and migration setup.
- **B. Optional data package.** A separate package, planned as `Backplane.Data.MySql`, gives a
  module an ElementSql storage manager for a named connection and a migration runner. Abstractions
  stays free of ElementSql; only modules that opt in pay for it. **Chosen.**
- **C. Host-provided storage in Abstractions.** Rejected: it is point 1 above. It forces ElementSql
  and MySqlConnector on every module author.

## Decision

Option B.

- **Data package.** `Backplane.Data.MySql` is optional. A module that stores data references it
  (in addition to `Backplane.Abstractions`). The architecture rule that a module references only
  Backplane projects stays true: the data package is the one allowed Backplane package besides
  Abstractions, and it never references the Host or another module.
- **Abstractions** no longer allows ElementSql. An architecture test fails if it references
  ElementSql or MySqlConnector packages.
- **Migration tool: DbUp**, not Flyway. Flyway is a Java tool run in a container and cannot read
  scripts embedded in a NuGet package's assembly. DbUp is a .NET library that runs SQL scripts
  embedded in an assembly. The runner in the data package wraps it.
- **Where migrations live.** `Migrations/V{n}__Description.sql` in the module, embedded in the
  module's assembly as resources. The runner finds them relative to that assembly, so a module in
  another repository works the same way. The naming keeps the existing `V{n}__` convention;
  the runner orders scripts by `n`.
- **History.** One DbUp journal table per module, `dbup_history_<moduleid>`, so version numbers
  are per module.
- **Where migrations run: in the host at startup, before the app serves requests.** The host
  runs each registered data module's migrations in order, then starts serving. A deploy still
  starts one new container, so "a deploy runs migrations, then starts the new app" holds, and
  the schema must still work with the previous release (expand/contract). A separate Flyway
  container is dropped for this reason.
- **A failed migration stops the host.** The host refuses to start, logs which module and script
  failed, and does not start without that module.
- **Tests.** The planned `Backplane.Testing` fixture starts MySQL in Testcontainers and applies
  migrations by calling the same runner on the module's assembly.

## Consequences

- Concurrent starts of several host instances need the runner to take a lock (for example MySQL
  `GET_LOCK`) so migrations run once. This is part of the runner issue.
- The AppHost runs a MySQL container but no Flyway container.
- Abstractions probably needs no change. If the data package needs a module to say "I have
  migrations in this assembly", it adds the smallest contract it can, in its own issue.

## Follow-up issues to open

1. `Backplane.Data.MySql` package: named connection registration and ElementSql storage manager.
2. Migration runner (DbUp): embedded `V{n}__*.sql`, `dbup_history_<moduleid>` per module, runs at
   host startup before serving, takes a lock, fails startup on error.
3. Add MySQL to the AppHost, and update the stale Flyway comment in
   `src/Backplane.AppHost/AppHost.cs` (no Flyway registration exists to replace).
4. `tests/Backplane.Testing/`: shared MySQL fixture that calls the runner.
5. Only if the runner needs it: a contract in Abstractions for a module to declare its migrations
   assembly.
