using System.Net;
using Backplane.Host.Tests.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Backplane.Host.Tests;

public sealed class ProductionConfigurationTests
{
    private static readonly SchemeRecorder _seenSchemes = new();
    private const string ClientAddress = "10.1.2.3";

    [Fact]
    public async Task ForwardedHeaders_FromTrustedProxy_AreHonouredWithoutRedirect()
    {
        await using var factory = CreateFactory(("Backplane:ForwardedHeaders:KnownProxies:0", ClientAddress));
        using var client = factory.CreateClient();

        var response = await GetHomeAsync(client);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("https", _seenSchemes.Last);
    }

    [Fact]
    public async Task ForwardedHeaders_FromTrustedNetwork_AreHonoured()
    {
        await using var factory = CreateFactory(("Backplane:ForwardedHeaders:KnownNetworks:0", "10.0.0.0/8"));
        using var client = factory.CreateClient();

        var response = await GetHomeAsync(client);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("https", _seenSchemes.Last);
    }

    [Fact]
    public async Task ForwardedHeaders_FromUntrustedAddress_AreIgnored()
    {
        await using var factory = CreateFactory(("Backplane:ForwardedHeaders:KnownProxies:0", "10.9.9.9"));
        using var client = factory.CreateClient();

        var response = await GetHomeAsync(client);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("http", _seenSchemes.Last);
    }

    [Fact]
    public async Task Request_WhenAppListensOnHttpOnly_IsNotRedirected()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AlivenessEndpoint_WithoutCredentials_IsAnonymous()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/alive", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(response.Headers.WwwAuthenticate.FirstOrDefault());
    }

    [Fact]
    public async Task DataProtection_WithKeyDirectory_PersistsKeysThere()
    {
        var directory = Directory.CreateTempSubdirectory("backplane-keys");
        try
        {
            await using var factory = CreateFactory(("Backplane:DataProtection:KeyDirectory", directory.FullName));
            using var client = factory.CreateClient();

            var protectedValue = factory.Services.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("test").Protect("secret");

            Assert.NotEmpty(directory.GetFiles("key-*.xml"));
            Assert.Equal("secret", factory.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("test").Unprotect(protectedValue));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task DataProtection_ApplicationName_IsFixedByDefault()
    {
        var directory = Directory.CreateTempSubdirectory("backplane-keys");
        try
        {
            await using var factory = CreateFactory(("Backplane:DataProtection:KeyDirectory", directory.FullName));
            using var client = factory.CreateClient();
            var protectedValue = factory.Services.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("test").Protect("secret");

            // A provider built from the same directory and the documented default name reads what the host wrote.
            var other = DataProtectionProvider.Create(directory, options => options.SetApplicationName("Backplane"));

            Assert.Equal("secret", other.CreateProtector("test").Unprotect(protectedValue));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Startup_WhenDashboardFileIsMissing_LogsTheFullPath()
    {
        var logs = new CapturingLoggerProvider();
        await using var factory = CreateFactory(("Backplane:DashboardFile", "/nonexistent/mount/backplane.yml"))
            .WithWebHostBuilder(builder => builder.ConfigureLogging(logging => logging.AddProvider(logs)));
        using var client = factory.CreateClient();

        Assert.Contains(logs.Messages, message => message.Contains("/nonexistent/mount/backplane.yml", StringComparison.Ordinal));
    }

    private static Task<HttpResponseMessage> GetHomeAsync(HttpClient client)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("X-Forwarded-Proto", "https");
        request.Headers.Add("X-Forwarded-For", "203.0.113.7");
        return client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    // TestServer has no client address, so a startup filter sets the one the proxy would connect from.
    private static WebApplicationFactory<Program> CreateFactory(params (string Key, string Value)[] settings) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Backplane:DashboardFile", "/nonexistent/production.yml");
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }

            builder.ConfigureServices(services => services.AddTransient<IStartupFilter, RemoteAddressStartupFilter>());
        });

    private sealed class RemoteAddressStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(ClientAddress);

                // Runs as the response starts, after the forwarded-headers middleware has had its say.
                context.Response.OnStarting(() =>
                {
                    _seenSchemes.Last = context.Request.Scheme;
                    return Task.CompletedTask;
                });
                return nextMiddleware();
            });
            next(app);
        };
    }

    private sealed class SchemeRecorder
    {
        public string? Last { get; set; }
    }
}
