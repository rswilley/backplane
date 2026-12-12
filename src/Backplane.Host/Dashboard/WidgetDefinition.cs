namespace Backplane.Host.Dashboard;

/// <summary>A widget placed on a page.</summary>
/// <param name="Type">The widget type used in the dashboard file.</param>
/// <param name="Title">The title shown above the widget, if any.</param>
/// <param name="Component">The widget's component type.</param>
/// <param name="Settings">The validated settings record.</param>
/// <param name="DataKey">Identifies the cached data of a loading widget; null for a widget with no loader.</param>
/// <param name="Refresh">How often a loading widget's data is refreshed; null for a widget with no loader.</param>
public sealed record WidgetDefinition(string Type, string? Title, Type Component, object Settings, string? DataKey = null, TimeSpan? Refresh = null);
