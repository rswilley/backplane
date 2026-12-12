using Backplane.Abstractions;

namespace Backplane.Host;

/// <summary>Registers the modules a Backplane host uses.</summary>
public sealed class BackplaneBuilder
{
    private readonly IServiceCollection _services;
    private readonly IConfiguration _configuration;

    internal BackplaneBuilder(IServiceCollection services, IConfiguration configuration)
    {
        _services = services;
        _configuration = configuration;
    }

    /// <summary>Registers a module: runs its <c>ConfigureServices</c> and makes its widgets available.</summary>
    public BackplaneBuilder AddModule<TModule>()
        where TModule : IDashboardModule, new()
    {
        var module = new TModule();
        module.ConfigureServices(_services, _configuration);
        _services.AddSingleton<IDashboardModule>(module);
        return this;
    }
}
