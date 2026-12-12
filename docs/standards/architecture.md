# Architecture standards

## Concepts

| Concept | What it is |
|---|---|
| **Host** | The Blazor Server app: layout, navigation, config, auth, theming, caching, background refresh |
| **Module** | An assembly that plugs into the host. It can add pages, data, services and widgets |
| **Widget** | A tile placed on a dashboard page through config. Any module can provide one |

## Projects

```
src/
  Backplane.AppHost/            Aspire orchestration (MySQL, Keycloak, Flyway, Host)
  Backplane.ServiceDefaults/    OpenTelemetry, health checks, resilience
  Backplane.Abstractions/       Contracts modules build against. Kept small.
  Backplane.Host/               Blazor Server app
  Backplane.Widgets.Core/       Built-in widgets (clock, bookmarks, RSS, ...)
  Modules/
    Backplane.Modules.<Name>/   One project per module
tests/
  Backplane.<Project>.Tests/    One test project per production project
  Backplane.Architecture.Tests/ Enforces the dependency rules below
  Backplane.Testing/            Shared test fixtures (MySQL container, migrations)
```

## Dependency rules (enforced by architecture tests)

- `Backplane.Abstractions` depends on nothing in this repo. Outside packages: only
  `Microsoft.Extensions.*` abstractions, ASP.NET Core component types and ElementSql interfaces.
- **A module references only `Backplane.Abstractions`.** It never references the Host, another
  module or `Backplane.Widgets.Core`.
- Only the Host references modules. Modules are loaded at compile time: the Host references
  each module project and discovers its `IDashboardModule`.
- If two modules need to share something, the shared part becomes a contract in Abstractions,
  and that needs an issue that explains why.

## A module's shape

```
src/Modules/Backplane.Modules.Finance/
  FinanceModule.cs                   IDashboardModule: services, navigation, policies
  Data/                              Entities (records) shared by several features
  Features/
    Transactions/
      Import/
        ImportTransactions.cs        The use case: one public method, owns its unit of work
        ImportTransactionsPage.razor
        CsvStatementParser.cs
      List/
        TransactionsPage.razor
        TransactionPageQuery.cs      IQuery<T>
    NetWorth/
      NetWorthWidget.razor           [Widget("finance.net-worth")]
      NetWorthWidgetSettings.cs
      NetWorthQuery.cs
  Migrations/
    V1__Create_accounts.sql
```

- **Vertical slices.** A feature's component, use-case class, queries and helpers live in one
  folder. Organise by feature, not by technical layer: no `Services/`, `Repositories/` or
  `Models/` folders.
- **One class per use case**, named as a verb phrase (`ImportTransactions`,
  `CategorizeTransaction`). It has one public async method and owns its transaction boundary.
  No MediatR, no dispatchers, no "interactor" or "manager" layers.
- Components never use `IStorageManager` directly. They call the slice's use-case class, which
  makes the logic testable without rendering UI.
- `Data/` holds only entities used by more than one feature. A query's result records live in
  the feature that uses them.

## Module identity

- Every module has a short, lowercase, stable **module id**: `finance`, `sqlreports`.
- The module id prefixes everything the module owns:
  - widget types: `finance.net-worth`
  - table names: `finance_transactions`
  - routes: `/finance/...`
  - authorization policies: `finance.user`
  - the Flyway history table: `flyway_history_finance`
  - config section: `Modules:Finance`
- A module id never changes after release. It is part of users' config files and database schema.

## Widgets

- A widget is a Razor component inheriting `DashboardWidget<TSettings>` and marked
  `[Widget("<moduleid>.<name>")]`. A Core widget has no prefix (`clock`, `rss`).
- Its settings are a `sealed record` bound from the widget's YAML block and validated at
  startup. A bad widget config is a startup error that names the page and widget, not a blank tile.
- A widget declares its cache duration. The host owns refreshing and caching. Widgets don't
  start their own timers.
- One widget's failure never breaks the page. The host wraps each widget in an error boundary,
  so widgets don't need their own catch-all.

## Adding things

- **New module:** copy the shape above, add `<Name>Module.cs`, add a project reference from the
  Host, add a migrations folder. Register it in the AppHost's Flyway setup.
- **New package dependency:** add its version to `Directory.Packages.props` (central package
  management) and justify it in the PR description. Prefer the BCL and `Microsoft.Extensions.*`.
