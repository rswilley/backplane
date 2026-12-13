# Architecture standards

## Concepts

| Concept | What it is |
|---|---|
| **Host** | The Blazor Server app: layout, navigation, config, auth, theming, caching, background refresh |
| **Module** | An assembly that plugs into the host. It can add pages, data, services and widgets. Every widget, built-in or not, comes from a module |
| **Widget** | A tile placed on a dashboard page through config. Any module can provide one |

## Projects

```
src/
  Backplane.AppHost/            Aspire orchestration (MySQL, Keycloak, Host)
  Backplane.ServiceDefaults/    OpenTelemetry, health checks, resilience
  Backplane.Abstractions/       Contracts modules build against. Kept small.
  Backplane.Host/               Blazor Server app
  Modules/
    Backplane.Modules.<Name>/   Example modules that ship with Backplane (Bookmarks, Rss, ...)
tests/
  Backplane.<Project>.Tests/    One test project per production project
  Backplane.Architecture.Tests/ Enforces the dependency rules below
  Backplane.Testing/            Shared test fixtures (MySQL container, migrations applied by the runner)
```

## Dependency rules (enforced by architecture tests)

- `Backplane.Abstractions` depends on nothing in this repo. Outside packages: only
  `Microsoft.Extensions.*` abstractions and ASP.NET Core component types. It never references
  ElementSql or MySqlConnector, so a module with no data pays nothing for them.
- **A module references only `Backplane.Abstractions`**, plus the optional `Backplane.Data.MySql`
  if it stores data in MySQL (see [the decision record](../decisions/0001-module-data.md)). It never
  references the Host or another module. This is what lets modules outside this repository work the same way (see Distribution).
- Only the Host references modules. Modules are loaded at compile time: the Host references
  each module project and registers it explicitly in `Program.cs`. There is no assembly scanning
  beyond the registered modules' own assemblies, where the host finds their `[Widget]` types.
- If two modules need to share something, the shared part becomes a contract in Abstractions,
  and that needs an issue that explains why.

## A module's shape

A widget-only module is small: a module class and one folder per widget. A module that is a full
app adds pages, data and migrations. The example below is illustrative (a "tasks" app), not a
module in this repository.

```
src/Modules/Backplane.Modules.Tasks/
  TasksModule.cs                     IDashboardModule: services, navigation, policies
  Data/                              Entities (records) shared by several features
  Features/
    Items/
      Import/
        ImportItems.cs               The use case: one public method, owns its unit of work
        ImportItemsPage.razor
        CsvItemParser.cs
      List/
        ItemsPage.razor
        ItemPageQuery.cs             IQuery<T>
    DueToday/
      DueTodayWidget.razor           [Widget("tasks.due-today")]
      DueTodayWidgetSettings.cs
      DueTodayQuery.cs
  Migrations/
    V1__Create_items.sql
```

- **Vertical slices.** A feature's component, use-case class, queries and helpers live in one
  folder. Organise by feature, not by technical layer: no `Services/`, `Repositories/` or
  `Models/` folders.
- **One class per use case**, named as a verb phrase (`ImportItems`,
  `CompleteItem`). It has one public async method and owns its transaction boundary.
  No MediatR, no dispatchers, no "interactor" or "manager" layers.
- Components never use `IStorageManager` directly. They call the slice's use-case class, which
  makes the logic testable without rendering UI.
- `Data/` holds only entities used by more than one feature. A query's result records live in
  the feature that uses them.

## Module identity

- Every module has a short, lowercase, stable **module id**: `bookmarks`, `rss`, `tasks`.
- The module id prefixes everything the module owns:
  - widget types: `tasks.due-today` (a module with one widget may use just its id: `bookmarks`)
  - table names: `tasks_items`
  - routes: `/tasks/...`
  - authorization policies: `tasks.user`
  - the migration history table: `dbup_history_tasks`
  - config section: `Modules:Tasks`
- A module id never changes after release. It is part of users' config files and database schema.

## Widgets

- A widget is a Razor component inheriting `DashboardWidget<TSettings>` and marked
  `[Widget("<moduleid>.<name>")]`, or `[Widget("<moduleid>")]` for a module's only widget.
- Its settings are a `sealed record` bound from the widget's YAML block and validated at
  startup. A bad widget config is a startup error that names the page and widget, not a blank tile.
- A widget declares its cache duration. The host owns refreshing and caching. Widgets don't
  start their own timers.
- One widget's failure never breaks the page. The host wraps each widget in an error boundary,
  so widgets don't need their own catch-all.

## Adding things

- **New example module:** only for something generally useful (bookmarks, RSS, a clock), never
  for one person's setup. Copy the shape above, add `<Name>Module.cs`, reference it from the Host
  and register it in `Program.cs`. If it has data, reference `Backplane.Data.MySql`, add a `Migrations/` folder whose
  `V{n}__*.sql` files are embedded resources, and register the module's migrations through the
  data package. The host runs them at startup. The AppHost has no per-module setup.
- **New package dependency:** add its version to `Directory.Packages.props` (central package
  management) and justify it in the PR description. Prefer the BCL and `Microsoft.Extensions.*`.

## Distribution (planned)

Backplane will be published as NuGet packages, so people write modules in their own repositories
instead of forking this one. Not built yet; until then, keep these true so it stays possible:

- **`Backplane.Abstractions`** is the module author's package. Keep it small and stable: every
  public type in it is an API that other people's code compiles against.
- **The Host becomes a library** that a user's own small host project references. Its setup goes
  through public extension methods (for example `builder.AddBackplane(...)` with explicit module
  registration, and `app.MapBackplane()`), not code that only works inside `Program.cs` here.
- **Nothing in the Host or Abstractions may assume a module lives in this repository.** Modules are
  registered, not discovered by scanning, and they find their own files (migrations, static
  assets) relative to their own assembly. Migrations are embedded in it and run by the host.
- **`Backplane.Data.MySql`** is an optional package for modules that store data: an ElementSql
  storage manager for a named connection, and the migration runner.
- Packaging, versioning and the template for a user's host project get their own issues.
