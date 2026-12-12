using Microsoft.AspNetCore.Components;

namespace Backplane.Abstractions;

/// <summary>
/// Base class of a widget that shows data loaded by an <see cref="IWidgetLoader{TSettings, TData}"/>.
/// The host renders the loading, empty and error states itself, and creates the widget only when it has data.
/// </summary>
/// <typeparam name="TSettings">The widget's settings record.</typeparam>
/// <typeparam name="TData">The loader's data record.</typeparam>
public abstract class DashboardWidget<TSettings, TData> : DashboardWidget<TSettings>
    where TSettings : class
    where TData : class, IWidgetData
{
    /// <summary>The latest loaded data. The host replaces it whenever a refresh succeeds.</summary>
    [Parameter, EditorRequired]
    public TData Data { get; set; } = null!; // The host always passes it once data exists.
}
