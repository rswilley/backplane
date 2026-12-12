using Backplane.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Backplane.Modules.Bookmarks;

/// <summary>A titled list of links. The smallest useful module, and a template for writing your own.</summary>
public sealed class BookmarksModule : IDashboardModule
{
    public string Id => "bookmarks";

    public string DisplayName => "Bookmarks";

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // The bookmarks widget is static, so the module has no services to register.
    }
}
