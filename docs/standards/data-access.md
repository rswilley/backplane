# Data access standards

## Stack

These rules cover modules in this repository (and the host, if it ever owns tables). Backplane
doesn't require a database: a module written elsewhere may use any store, or none. A module that
follows these standards is still the recommended shape.

- **[ElementSql](https://github.com/rswilley/ElementSql)** over Dapper for all app data access.
- **MySQL 8** is the supported database. The driver is **MySqlConnector**.
- **`Backplane.Data.MySql`** (planned, optional) gives a module its storage manager and runs its
  migrations, using **DbUp**. The choice is recorded in
  [0001-module-data.md](../decisions/0001-module-data.md).
- The migration runner owns the schema. The app never creates or alters tables any other way.

The connection factory is configurable, so you can register another Dapper-supported provider.
But **SQL in this repo is written for MySQL.** Keep it portable where that's free (standard joins,
`COALESCE` over `IFNULL`). Supporting another database officially is its own issue: a test
matrix plus fixes for the dialect differences.

## Sessions and units of work

- **Reads:** `using var session = await storageManager.StartSessionAsync()`.
- **Writes:** `using var tx = await storageManager.StartUnitOfWorkAsync()`. Set
  `tx.WasSuccessful = true` as the **last** statement, after every write has succeeded. Never set
  it early, and never set it inside a `catch`.
- One session or unit of work per use case, opened in the use-case class and disposed when it
  ends. Never hold a connection in a component, a singleton or a Blazor circuit.
- No repositories. Use `InsertAsync`, `GetByIdAsync`, `UpdateAsync`, `DeleteAsync` and
  `WhereAsync` for simple cases, and an `IQuery<T>` for anything else.

## Writing SQL

- **SQL lives only in `IQuery<T>` classes**, in the feature folder that uses them, named
  `<What>Query` (`ItemPageQuery`). Exception: a module whose purpose is to run SQL that the user
  configures (see [security.md](security.md#user-configured-queries)).
- **Always parameterize.** Never build SQL by concatenating or interpolating values. Identifiers
  that change at runtime (a sort column, for example) come from an allow-list in code, never
  from user input.
- Write SQL as a raw string literal (`"""`), with keywords in uppercase and one clause per line.
- Select the columns you need. No `SELECT *`.
- Page every list that can grow (`LIMIT @Take OFFSET @Skip`, or keyset paging for large tables).
- Every query that a page or widget runs regularly has an index that supports it. Add the index
  in the same pull request.

## Schema conventions

| Thing | Convention | Example |
|---|---|---|
| Table | `<moduleid>_<plural_snake_case>` | `tasks_items` |
| Column | PascalCase, matching the entity property (ElementSql maps by name) | `ListId`, `DueOn` |
| Primary key | `Id BIGINT UNSIGNED AUTO_INCREMENT` ↔ `ulong` | |
| Foreign key | `<Entity>Id`, with a real `FOREIGN KEY` constraint | `ListId` |
| Money | `DECIMAL(19,4)` ↔ `decimal` | `Amount` |
| Timestamp | `DATETIME(6)` in UTC, property ends in `Utc` | `CreatedAtUtc` |
| Calendar date | `DATE` ↔ `DateOnly` | `DueOn` |
| Boolean | `TINYINT(1)` ↔ `bool` | `IsArchived` |
| Enum | `VARCHAR` holding the name, not the number | `Priority = 'High'` |
| Strings | `VARCHAR(n)` with an explicit, considered length. `utf8mb4`. | |
| Index | `IX_<table>_<columns>`, unique `UX_...` | `IX_tasks_items_ListId_DueOn` |

Entities are `record`s that derive from `EntityBase<ulong>`, with `[Table("...")]` and `[Key]`
on `Id`.

## Migrations (DbUp)

- Each module's migrations live in the module, in `Migrations/V{n}__Description.sql` (for example
  `V3__Add_budget_rollover.sql`), embedded in the module's assembly. The runner finds them
  relative to that assembly, so this works for modules from NuGet. Host-owned tables, if any,
  live in `src/Backplane.Host/Migrations` the same way.
- The host runs every registered data module's migrations **at startup, before it serves
  requests**. If a migration fails, the host refuses to start.
- Each module has its own history table (`dbup_history_<moduleid>`), so version numbers
  are per module.
- **Never edit a migration that has been merged.** Fix it with a new migration.
- **Forward-only and backward compatible.** A deploy runs migrations, then serves with the new
  app (both happen when the new container starts), so the schema must also work with the previous release. Use expand/contract: add the new
  column, ship code that uses it, then remove the old column in a later release.
- Destructive changes (`DROP`, narrowing a type, `NOT NULL` without a default on a populated
  table) must say so in the PR title and include a note on what happens to existing data.
- Seed data for local development goes in `db/dev/`, outside the migration folders, so the runner
  never runs it in production.
