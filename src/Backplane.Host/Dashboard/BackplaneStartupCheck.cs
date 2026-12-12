namespace Backplane.Host.Dashboard;

/// <summary>Injecting the catalog and dashboard here makes bad configuration fail startup, not the first request.</summary>
internal sealed class BackplaneStartupCheck(WidgetCatalog catalog, DashboardDefinition dashboard, ILogger<BackplaneStartupCheck> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Backplane loaded {WidgetTypes} widget types and {Pages} pages from {File}", catalog.Widgets.Count, dashboard.Pages.Count, dashboard.FilePath);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
