# Backplane

A self-hosted dashboard you extend with modules. The host is a Blazor Server app, set up with
YAML, that shows widgets on configurable pages. Each module is its own assembly and can add
widgets, full pages and its own data.

Backplane ships the host and a few small **example modules** that double as useful built-ins
(bookmarks, RSS feeds, ...). Anything specific to you, such as a finance app or a widget that runs
your own SQL, is a module you write. The plan is to publish Backplane as NuGet packages, so your
modules live in your own repository and reference Backplane, instead of in a fork.

> **Status:** early. The solution skeleton and CI are in place. Features are built issue by issue.

## Stack

.NET 11 / C# 15 · Blazor (Interactive Server) · Aspire · OIDC sign-in (any provider;
Keycloak for local development) · xUnit v3, NSubstitute, Testcontainers. Deployed as containers
with Docker Compose.

Modules bring their own data. The modules in this repository that store data use MySQL 8 with
[ElementSql](https://github.com/rswilley/ElementSql) and Flyway, but a module you write can use
any store, or none.

## Running locally

Prerequisites: the .NET 11 SDK, the [Aspire CLI](https://get.aspire.dev) and Docker.

```bash
dotnet run --project src/Backplane.AppHost
```

## Contributing

Read [AGENTS.md](AGENTS.md) and the [coding standards](docs/standards/README.md) first.
Every change goes through a pull request, with CI and a review. Most work is done by agents from
labelled issues; [docs/factory.md](docs/factory.md) explains the flow.

## License

[MIT](LICENSE)
