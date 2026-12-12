using System.Collections.Concurrent;

namespace Backplane.Host.Dashboard;

/// <summary>
/// Loads the data of every loading widget on the dashboard in the background and keeps the latest result in memory.
/// Pages only read the cache; they never call a loader.
/// </summary>
internal sealed class WidgetRefreshService : BackgroundService
{
    /// <summary>A load that takes longer than this is cancelled and counts as a failure.</summary>
    public static readonly TimeSpan LoadTimeout = TimeSpan.FromSeconds(30);

    private readonly Dictionary<string, Entry> _entries;
    private readonly ConcurrentDictionary<string, WidgetSnapshot> _snapshots = new(StringComparer.Ordinal);
    private readonly IServiceScopeFactory _scopes;
    private readonly TimeProvider _time;
    private readonly ILogger<WidgetRefreshService> _logger;

    public WidgetRefreshService(DashboardDefinition dashboard, WidgetCatalog catalog, IServiceScopeFactory scopes, TimeProvider time, ILogger<WidgetRefreshService> logger)
    {
        _scopes = scopes;
        _time = time;
        _logger = logger;
        _entries = dashboard.Pages
            .SelectMany(p => p.Columns)
            .SelectMany(c => c.Widgets)
            .Where(w => w.DataKey is not null && w.Refresh is not null)
            .GroupBy(w => w.DataKey!, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => new Entry(g.Key, g.First().Type, g.First().Settings, g.Min(w => w.Refresh!.Value), catalog.TryGet(g.First().Type, out var r) ? r.Loader! : throw new InvalidOperationException($"Widget type '{g.First().Type}' is not registered.")),
                StringComparer.Ordinal);
    }

    /// <summary>Raised, with the data key, after an entry's snapshot changes. Runs on a background thread.</summary>
    public event Action<string>? Changed;

    public WidgetSnapshot GetSnapshot(string dataKey) => _snapshots.GetValueOrDefault(dataKey, WidgetSnapshot.Loading);

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(_entries.Values.Select(entry => RunAsync(entry, stoppingToken)));

    private async Task RunAsync(Entry entry, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var snapshot = await LoadAsync(entry, stoppingToken);
                var delay = Task.Delay(entry.Interval, _time, stoppingToken); // Started before publishing so a test that sees the change can advance the clock.
                Publish(entry, snapshot);
                await delay;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    private async Task<WidgetSnapshot> LoadAsync(Entry entry, CancellationToken stoppingToken)
    {
        try
        {
            using var timeout = new CancellationTokenSource(LoadTimeout, _time);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, timeout.Token);
            using var scope = _scopes.CreateScope();

            // WaitAsync also frees us from a loader that ignores its token.
            var data = await entry.Loader.LoadAsync(scope.ServiceProvider, entry.Settings, linked.Token).WaitAsync(linked.Token);
            return new WidgetSnapshot(WidgetDataState.Ready, data);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // A background loop boundary: one widget's failure must not stop its own or any other refresh.
            _logger.LogWarning(ex, "Refreshing the data of widget type {WidgetType} failed", entry.WidgetType);
            var previous = GetSnapshot(entry.Key);
            return previous.State == WidgetDataState.Ready
                ? previous with { RefreshFailed = true }
                : new WidgetSnapshot(WidgetDataState.Failed);
        }
    }

    private void Publish(Entry entry, WidgetSnapshot snapshot)
    {
        _snapshots[entry.Key] = snapshot;
        try
        {
            Changed?.Invoke(entry.Key);
        }
        catch (Exception ex)
        {
            // A misbehaving subscriber must not end the refresh loop.
            _logger.LogError(ex, "A subscriber to widget data changes failed");
        }
    }

    private sealed record Entry(string Key, string WidgetType, object Settings, TimeSpan Interval, WidgetLoaderRegistration Loader);
}
