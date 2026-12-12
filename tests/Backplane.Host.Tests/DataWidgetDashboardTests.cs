using Backplane.Host.Dashboard;
using Backplane.Host.Tests.Support;

namespace Backplane.Host.Tests;

public sealed class DataWidgetDashboardTests
{
    private static readonly WidgetCatalog _catalog = WidgetCatalog.Create([new TestModule()]);

    [Fact]
    public void Catalog_WithLoaderWidget_RegistersTheLoaderAndDefaultInterval()
    {
        Assert.True(_catalog.TryGet("test.data", out var registration));

        Assert.Equal(typeof(ControllableLoader), registration.Loader!.LoaderType);
        Assert.Equal(TimeSpan.FromMinutes(5), registration.Loader.DefaultRefresh);
    }

    [Fact]
    public void Catalog_WithWidgetWithoutLoader_HasNoLoader()
    {
        Assert.True(_catalog.TryGet("test.echo", out var registration));

        Assert.Null(registration.Loader);
    }

    [Fact]
    public void Load_WithoutCache_UsesTheWidgetsDefaultInterval()
    {
        var widget = LoadOnlyWidget("- type: test.data\n  name: a");

        Assert.Equal(TimeSpan.FromMinutes(5), widget.Refresh);
        Assert.NotNull(widget.DataKey);
    }

    [Fact]
    public void Load_WithCache_OverridesTheInterval()
    {
        var widget = LoadOnlyWidget("- type: test.data\n  cache: 15m\n  name: a");

        Assert.Equal(TimeSpan.FromMinutes(15), widget.Refresh);
    }

    [Fact]
    public void Load_WithInvalidCache_FailsNamingPageAndWidget()
    {
        var ex = Assert.Throws<DashboardConfigurationException>(() => LoadOnlyWidget("- type: test.data\n  title: Feed\n  cache: soon"));

        var error = Assert.Single(ex.Errors);
        Assert.Contains("Page 'P'", error, StringComparison.Ordinal);
        Assert.Contains("'Feed'", error, StringComparison.Ordinal);
        Assert.Contains("'soon'", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_WithCacheOnWidgetWithoutLoader_Fails()
    {
        var ex = Assert.Throws<DashboardConfigurationException>(() => LoadOnlyWidget("- type: test.echo\n  text: hi\n  cache: 5m"));

        Assert.Contains("doesn't load data", Assert.Single(ex.Errors), StringComparison.Ordinal);
    }

    [Fact]
    public void Load_WithWidgetWithoutLoader_HasNoDataKeyOrInterval()
    {
        var widget = LoadOnlyWidget("- type: test.echo\n  text: hi");

        Assert.Null(widget.DataKey);
        Assert.Null(widget.Refresh);
    }

    [Fact]
    public void Load_WithSameTypeAndSettings_SharesTheDataKey()
    {
        var dashboard = LoadDashboard("""
            - type: test.data
              name: a
              title: One
            - type: test.data
              name: a
              title: Two
              cache: 1h
            - type: test.data
              name: b
            """);

        var keys = dashboard.Pages[0].Columns[0].Widgets.Select(w => w.DataKey).ToList();
        Assert.Equal(keys[0], keys[1]);
        Assert.NotEqual(keys[0], keys[2]);
    }

    private static WidgetDefinition LoadOnlyWidget(string widgetYaml) =>
        Assert.Single(LoadDashboard(widgetYaml).Pages[0].Columns[0].Widgets);

    private static DashboardDefinition LoadDashboard(string widgetsYaml)
    {
        var indented = string.Join("\n", widgetsYaml.Split('\n').Select(l => "          " + l));
        var yaml = $"pages:\n  - title: P\n    columns:\n      - size: full\n        widgets:\n{indented}\n";
        return DashboardLoader.Load(DashboardFiles.Write(yaml), _catalog);
    }
}
