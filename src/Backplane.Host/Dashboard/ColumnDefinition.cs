namespace Backplane.Host.Dashboard;

public sealed record ColumnDefinition(ColumnSize Size, IReadOnlyList<WidgetDefinition> Widgets);
