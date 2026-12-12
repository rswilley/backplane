namespace Backplane.Host.Dashboard;

internal sealed record WidgetRegistration(string Type, Type Component, Type SettingsType, WidgetLoaderRegistration? Loader = null);
