# Blazor standards

The host is a Blazor Web App in **Interactive Server** render mode. Every component runs on
the server, inside a user's SignalR circuit.

## Components

- Markup and a small `@code` block go in the `.razor` file. When the code grows past roughly
  40 lines, move it to a partial `.razor.cs` code-behind file.
- Components handle presentation: they bind data, handle events and call a use-case class.
  Business rules and SQL live in the slice's use-case and query classes (see
  [architecture.md](architecture.md)).
- Pass data down with `[Parameter]` and events up with `EventCallback`. Treat parameters as
  read-only inside the component.
- Load data in `OnInitializedAsync` or `OnParametersSetAsync`. Pass a `CancellationToken`
  that is cancelled when the component is disposed.
- Every async view has three states: loading, empty and error. Don't leave a blank area while
  data loads.
- Implement `IAsyncDisposable` or `IDisposable` when a component subscribes to events, timers
  or services. Unsubscribe there.
- Updates from a background thread go through `InvokeAsync(StateHasChanged)`.

## Circuit state

- Circuits live as long as a browser tab is open, so keep component state small. Don't hold
  large result sets or open connections in component fields.
- Never store per-user data in a singleton. Scoped services are per circuit.

## Pages and routes

- Module pages are under `/<moduleid>/...` and have `@attribute [Authorize(Policy = "<moduleid>.user")]`
  or a stricter policy.
- Page components end in `Page` (`TransactionsPage.razor`). Widgets end in `Widget`.
- Forms use `EditForm` with a model record and DataAnnotations validation. Validate again on
  the server in the use-case class. The UI check is a convenience, not a protection.

## Styling

- Use scoped CSS (`Component.razor.css`) for anything component-specific.
- Use only the theme's CSS variables (`var(--color-text)`, `var(--space-2)`, ...). No
  hard-coded colours, so the theme and dark mode keep working.
- No inline `style="..."` except for values computed at runtime, such as a bar's width.

## JavaScript

- Avoid JavaScript. If interop is unavoidable (a chart library, the clipboard), use an isolated
  JS module (`Component.razor.js`) loaded with `IJSRuntime.InvokeAsync<IJSObjectReference>("import", ...)`,
  and dispose it.
- No global scripts added to the layout for one component.

## Widgets

- Widgets are read-only views that render quickly. Expensive work runs in the host's cached
  refresh, never in the render path.
- A widget renders well at every column size: small, medium and full.
- Keep a widget's markup minimal. Link to the module's page for detail instead of cramming a
  table into a tile.
