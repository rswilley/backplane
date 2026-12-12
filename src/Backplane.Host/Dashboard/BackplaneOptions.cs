using System.ComponentModel.DataAnnotations;

namespace Backplane.Host.Dashboard;

internal sealed record BackplaneOptions
{
    /// <summary>The dashboard file, relative to the content root unless absolute.</summary>
    [Required]
    public string DashboardFile { get; init; } = "backplane.yml";
}
