using Backplane.Abstractions;

namespace Backplane.Host.Dashboard;

internal enum WidgetDataState
{
    /// <summary>The first load hasn't finished.</summary>
    Loading,

    /// <summary>There is data, possibly stale (see <see cref="WidgetSnapshot.RefreshFailed"/>).</summary>
    Ready,

    /// <summary>The first load failed and there is no data to show.</summary>
    Failed,
}

/// <summary>The cached state of one widget's data.</summary>
internal sealed record WidgetSnapshot(WidgetDataState State, IWidgetData? Data = null, bool RefreshFailed = false)
{
    public static WidgetSnapshot Loading { get; } = new(WidgetDataState.Loading);
}
