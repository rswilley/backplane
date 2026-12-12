using Backplane.Abstractions;
using Backplane.Host.Components;
using Backplane.Host.Dashboard;
using Microsoft.Extensions.Options;

namespace Backplane.Host;

public static class BackplaneExtensions
{
    /// <summary>Adds Backplane: the registered modules, the widget catalog and the dashboard from the YAML file.</summary>
    public static WebApplicationBuilder AddBackplane(this WebApplicationBuilder builder, Action<BackplaneBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configure);

        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();
        builder.Services.AddOptions<BackplaneOptions>()
            .BindConfiguration("Backplane")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        configure(new BackplaneBuilder(builder.Services, builder.Configuration));

        builder.Services.AddSingleton(sp => WidgetCatalog.Create(sp.GetServices<IDashboardModule>()));
        builder.Services.AddSingleton(sp => DashboardLoader.Load(
            Path.Combine(sp.GetRequiredService<IHostEnvironment>().ContentRootPath, sp.GetRequiredService<IOptions<BackplaneOptions>>().Value.DashboardFile),
            sp.GetRequiredService<WidgetCatalog>()));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<WidgetRefreshService>();
        builder.Services.AddHostedService(sp => sp.GetRequiredService<WidgetRefreshService>());
        builder.Services.AddHostedService<BackplaneStartupCheck>();

        return builder;
    }

    /// <summary>Maps Backplane's static assets and pages.</summary>
    public static WebApplication MapBackplane(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        return app;
    }
}
