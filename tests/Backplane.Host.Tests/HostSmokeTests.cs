using System.Net;
using System.Reflection;
using Backplane.ServiceDefaults;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Backplane.Host.Tests;

public sealed class HostSmokeTests
{
    [Fact]
    public async Task AlivenessEndpoint_WhenAppStarts_ReturnsHealthy()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(ServiceDefaultsExtensions.AlivenessEndpointPath, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task VersionEndpoint_WhenRequested_ReturnsAssemblyVersionWithoutCommitSuffix()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/version", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<VersionResponse>(TestContext.Current.CancellationToken);
        var expected = typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];
        Assert.NotNull(body);
        Assert.Equal(expected, body.Version);
        Assert.DoesNotContain("+", body.Version, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HomePage_WhenRequested_RendersAppName()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Contains("<h1>Backplane</h1>", html, StringComparison.Ordinal);
    }

    private sealed record VersionResponse(string Version);
}
