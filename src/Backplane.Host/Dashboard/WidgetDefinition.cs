namespace Backplane.Host.Dashboard;

public sealed record WidgetDefinition(string Type, string? Title, Type Component, object Settings);
