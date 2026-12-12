using Backplane.Host.Dashboard;
using Backplane.Host.Tests.Support;
using Backplane.Modules.Bookmarks;
using Backplane.Modules.Bookmarks.Features.Links;

namespace Backplane.Host.Tests;

public sealed class DashboardLoaderTests
{
    private static readonly WidgetCatalog _catalog = WidgetCatalog.Create([new BookmarksModule(), new TestModule()]);

    [Fact]
    public void Load_WithValidFile_ReturnsPagesColumnsAndSettings()
    {
        var path = DashboardFiles.Write("""
            pages:
              - title: My Home
                columns:
                  - size: small
                    widgets:
                      - type: bookmarks
                        title: Dev
                        links:
                          - title: GitHub
                            url: https://github.com
                  - size: full
                    widgets: []
              - title: Other
                slug: custom
                columns: []
            """);

        var dashboard = DashboardLoader.Load(path, _catalog);

        Assert.True(dashboard.FileFound);
        Assert.Equal(["my-home", "custom"], dashboard.Pages.Select(p => p.Slug));
        var home = dashboard.Pages[0];
        Assert.Equal([ColumnSize.Small, ColumnSize.Full], home.Columns.Select(c => c.Size));
        var widget = Assert.Single(home.Columns[0].Widgets);
        Assert.Equal("Dev", widget.Title);
        var settings = Assert.IsType<BookmarksWidgetSettings>(widget.Settings);
        var link = Assert.Single(settings.Links);
        Assert.Equal("GitHub", link.Title);
        Assert.Equal("https://github.com", link.Url);
    }

    [Fact]
    public void Load_WithMissingFile_ReturnsEmptyDashboardNamingTheFile()
    {
        var dashboard = DashboardLoader.Load("/nonexistent/backplane.yml", _catalog);

        Assert.False(dashboard.FileFound);
        Assert.Empty(dashboard.Pages);
        Assert.Equal("/nonexistent/backplane.yml", dashboard.FilePath);
    }

    [Fact]
    public void Load_WithWidgetWithoutSettings_BindsEmptySettings()
    {
        var path = DashboardFiles.Write(Page("""
            - type: bookmarks
            """));

        var dashboard = DashboardLoader.Load(path, _catalog);

        var widget = dashboard.Pages[0].Columns[0].Widgets[0];
        Assert.Empty(Assert.IsType<BookmarksWidgetSettings>(widget.Settings).Links);
        Assert.Null(widget.Title);
    }

    [Fact]
    public void Load_WithUnknownWidgetType_NamesPageAndPosition()
    {
        var error = SingleError(Page("""
            - type: bookmarks
            - type: nope
              title: Broken
            """));

        Assert.Contains("Page 'Home', column 1, widget 2 ('Broken')", error, StringComparison.Ordinal);
        Assert.Contains("'nope'", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_WithUnknownSettingsKey_NamesPageAndWidget()
    {
        var error = SingleError(Page("""
            - type: bookmarks
              title: Dev
              colour: red
            """));

        Assert.Contains("Page 'Home', column 1, widget 1 ('Dev')", error, StringComparison.Ordinal);
        Assert.Contains("colour", error, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("/relative/path")]
    [InlineData("ftp://example.com/file")]
    public void Load_WithBookmarkUrlThatIsNotHttp_FailsValidation(string url)
    {
        var error = SingleError(Page($"""
            - type: bookmarks
              links:
                - title: Bad
                  url: {url}
            """));

        Assert.Contains("Page 'Home', column 1, widget 1", error, StringComparison.Ordinal);
        Assert.Contains("Links[0]", error, StringComparison.Ordinal);
        Assert.Contains("http", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_WithBookmarkMissingTitle_FailsValidation()
    {
        var error = SingleError(Page("""
            - type: bookmarks
              links:
                - url: https://example.com
            """));

        Assert.Contains("Title", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_WithSettingsFailingValidation_NamesPageAndWidget()
    {
        var error = SingleError(Page("""
            - type: test.echo
              title: Echo
            """));

        Assert.Contains("Page 'Home', column 1, widget 1 ('Echo')", error, StringComparison.Ordinal);
        Assert.Contains("Text", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_WithTwoPagesSharingASlug_NamesBoth()
    {
        var path = DashboardFiles.Write("""
            pages:
              - title: Home
                columns: []
              - title: Other
                slug: home
                columns: []
            """);

        var ex = Assert.Throws<DashboardConfigurationException>(() => DashboardLoader.Load(path, _catalog));

        var error = Assert.Single(ex.Errors);
        Assert.Contains("'Home'", error, StringComparison.Ordinal);
        Assert.Contains("'Other'", error, StringComparison.Ordinal);
        Assert.Contains("'home'", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Q&A / Notes", "")]
    [InlineData("Home", "slug: a/b")]
    public void Load_WithSlugThatIsNotUrlSafe_NamesThePage(string title, string slugLine)
    {
        var path = DashboardFiles.Write($"pages:\n  - title: \"{title}\"\n    {slugLine}\n    columns: []\n");

        var ex = Assert.Throws<DashboardConfigurationException>(() => DashboardLoader.Load(path, _catalog));

        var error = Assert.Single(ex.Errors);
        Assert.Contains("Page 1", error, StringComparison.Ordinal);
        Assert.Contains("slug", error, StringComparison.Ordinal);
    }

    private static string Page(string widgets) =>
        "pages:\n  - title: Home\n    columns:\n      - size: full\n        widgets:\n"
        + string.Join('\n', widgets.TrimEnd().Split('\n').Select(line => "          " + line));

    private static string SingleError(string yaml)
    {
        var path = DashboardFiles.Write(yaml);
        var ex = Assert.Throws<DashboardConfigurationException>(() => DashboardLoader.Load(path, _catalog));
        return Assert.Single(ex.Errors);
    }
}
