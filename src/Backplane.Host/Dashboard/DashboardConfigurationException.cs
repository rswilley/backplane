namespace Backplane.Host.Dashboard;

/// <summary>Bad module or dashboard configuration. It carries every problem found, so one run reports them all.</summary>
internal sealed class DashboardConfigurationException(IReadOnlyList<string> errors)
    : InvalidOperationException("Backplane configuration is invalid:" + Environment.NewLine + "- " + string.Join(Environment.NewLine + "- ", errors))
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
