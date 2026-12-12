namespace Backplane.Abstractions;

/// <summary>
/// Loads the data for one widget instance. The host calls it in the background on the widget's refresh
/// interval and caches the result, so a widget never fetches while rendering. Register the implementation
/// in the module's <c>ConfigureServices</c>.
/// </summary>
/// <typeparam name="TSettings">The widget's settings record.</typeparam>
/// <typeparam name="TData">The data record the widget renders.</typeparam>
public interface IWidgetLoader<in TSettings, TData>
    where TSettings : class
    where TData : class, IWidgetData
{
    /// <summary>Loads the data. Throw to report a failure: the host keeps the last good data and logs it.</summary>
    Task<TData> LoadAsync(TSettings settings, CancellationToken cancellationToken);
}
