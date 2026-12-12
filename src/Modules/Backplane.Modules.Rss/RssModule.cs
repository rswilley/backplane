using System.Net.Http.Headers;
using Backplane.Abstractions;
using Backplane.Modules.Rss.Features.Feed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Backplane.Modules.Rss;

/// <summary>Shows the latest items from RSS and Atom feeds.</summary>
public sealed class RssModule : IDashboardModule
{
    public string Id => "rss";

    public string DisplayName => "RSS";

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RssOptions>()
            .BindConfiguration("Modules:Rss")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<RssFeedLoader>(client =>
            {
                client.Timeout = RssFeedLoader.RequestTimeout;
                client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Backplane", "1.0"));
            })
            .ConfigurePrimaryHttpMessageHandler(sp => PublicAddressGuard.CreateHandler(sp.GetRequiredService<IOptions<RssOptions>>().Value.AllowPrivateAddresses));
    }
}
