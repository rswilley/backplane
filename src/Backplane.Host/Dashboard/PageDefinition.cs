namespace Backplane.Host.Dashboard;

public sealed record PageDefinition(string Title, string Slug, IReadOnlyList<ColumnDefinition> Columns);
