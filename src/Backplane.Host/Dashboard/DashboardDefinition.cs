namespace Backplane.Host.Dashboard;

/// <summary>The validated contents of the dashboard file. <paramref name="FileFound"/> is false when the file is missing.</summary>
internal sealed record DashboardDefinition(string FilePath, bool FileFound, IReadOnlyList<PageDefinition> Pages);
