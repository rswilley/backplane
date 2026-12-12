using Microsoft.AspNetCore.Components;

namespace Backplane.Abstractions;

/// <summary>Base class of every widget component.</summary>
/// <typeparam name="TSettings">
/// A <c>sealed record</c> bound from the widget's block in the dashboard file and validated at startup.
/// </typeparam>
public abstract class DashboardWidget<TSettings> : ComponentBase
    where TSettings : class
{
    /// <summary>The widget's validated settings.</summary>
    [Parameter, EditorRequired]
    public TSettings Settings { get; set; } = null!; // The host always passes it; EditorRequired flags a missing one in markup.

    /// <summary>The title set in the dashboard file, if any. The host shows it above the widget.</summary>
    [Parameter]
    public string? Title { get; set; }
}
