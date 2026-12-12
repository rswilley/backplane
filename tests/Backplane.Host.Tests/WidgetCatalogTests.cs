using Backplane.Abstractions;
using Backplane.Host.Dashboard;
using Backplane.Host.Tests.Support;
using Backplane.Modules.Bookmarks;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Backplane.Host.Tests;

public sealed class WidgetCatalogTests
{
    [Fact]
    public void Create_WithRegisteredModules_FindsOnlyTheirWidgets()
    {
        var catalog = WidgetCatalog.Create([new BookmarksModule()]);

        Assert.True(catalog.TryGet("bookmarks", out _));
        Assert.False(catalog.TryGet("test.echo", out _));
    }

    [Fact]
    public void Create_WithTestModule_FindsItsWidgets()
    {
        var catalog = WidgetCatalog.Create([new TestModule()]);

        Assert.True(catalog.TryGet("test.echo", out var echo));
        Assert.Equal(typeof(EchoSettings), echo.SettingsType);
        Assert.True(catalog.TryGet("test.throwing", out _));
    }

    [Fact]
    public void Create_WithTwoModulesSharingAnId_NamesBoth()
    {
        var ex = Assert.Throws<DashboardConfigurationException>(() =>
            WidgetCatalog.Create([new TestModule(), new OtherTestModule()]));

        var error = Assert.Single(ex.Errors);
        Assert.Contains(typeof(TestModule).FullName!, error, StringComparison.Ordinal);
        Assert.Contains(typeof(OtherTestModule).FullName!, error, StringComparison.Ordinal);
        Assert.Contains("'test'", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Create_WithTwoWidgetsSharingAType_NamesBoth()
    {
        var ex = Assert.Throws<DashboardConfigurationException>(() =>
            WidgetCatalog.Create([new TestModule()], _ => [typeof(EchoWidget), typeof(DuplicateEchoWidget)]));

        var error = Assert.Single(ex.Errors);
        Assert.Contains(typeof(EchoWidget).FullName!, error, StringComparison.Ordinal);
        Assert.Contains(nameof(DuplicateEchoWidget), error, StringComparison.Ordinal);
        Assert.Contains("'test.echo'", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Create_WithWidgetTypeNotPrefixedByModuleId_NamesTheWidget()
    {
        var ex = Assert.Throws<DashboardConfigurationException>(() =>
            WidgetCatalog.Create([new TestModule()], _ => [typeof(UnprefixedWidget)]));

        var error = Assert.Single(ex.Errors);
        Assert.Contains(nameof(UnprefixedWidget), error, StringComparison.Ordinal);
        Assert.Contains("'rss'", error, StringComparison.Ordinal);
        Assert.Contains("'test'", error, StringComparison.Ordinal);
    }

    [Widget("rss")]
    private sealed class UnprefixedWidget : DashboardWidget<EchoSettings>
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
        }
    }

    private sealed class OtherTestModule : IDashboardModule
    {
        public string Id => "test";

        public string DisplayName => "Other";

        public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
        {
        }
    }

    [Widget("test.echo")]
    private sealed class DuplicateEchoWidget : DashboardWidget<EchoSettings>
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
        }
    }
}
