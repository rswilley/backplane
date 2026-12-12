using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Backplane.Abstractions;

/// <summary>The entry point of a module. The host registers each module explicitly.</summary>
public interface IDashboardModule
{
    /// <summary>The short, lowercase, stable module id, such as <c>bookmarks</c>. It never changes after release.</summary>
    string Id { get; }

    /// <summary>The name shown to users.</summary>
    string DisplayName { get; }

    /// <summary>Links this module adds to the navigation, shown after the dashboard pages.</summary>
    IReadOnlyList<NavItem> Navigation => [];

    /// <summary>Registers the module's services.</summary>
    void ConfigureServices(IServiceCollection services, IConfiguration configuration);
}
