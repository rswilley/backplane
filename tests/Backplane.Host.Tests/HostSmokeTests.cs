using System.Net;
using System.Reflection;
using Backplane.Host.Tests.Support;
using Backplane.ServiceDefaults;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Backplane.Host.Tests;

public sealed class HostSmokeTests
{
    [Fact]
    public async Task AlivenessEndpoint_WhenAppStarts_ReturnsHealthy()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(ServiceDefaultsExtensions.AlivenessEndpointPath, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task VersionEndpoint_WhenRequested_ReturnsAssemblyVersionWithoutCommitSuffix()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/version", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<VersionResponse>(TestContext.Current.CancellationToken);
        var expected = typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        Assert.NotNull(body);
        Assert.Equal(VersionFormatter.StripBuildMetadata(expected), body.Version);
        Assert.DoesNotContain("+", body.Version, StringComparison.Ordinal);
    }

    // The example dashboard has an rss widget, which would fetch real feeds.
    private static WebApplicationFactory<Program> CreateFactory() =>
        TestHost.CreateFactory().WithWebHostBuilder(builder =>
            builder.UseSetting("Backplane:DashboardFile", "/nonexistent/smoke.yml"));

    [Theory]
    [InlineData("1.2.3+abc", "1.2.3")]
    [InlineData("1.2.3", "1.2.3")]
    [InlineData("1.2.3-beta.1+abc", "1.2.3-beta.1")]
    public void StripBuildMetadata_WithInformationalVersion_RemovesCommitSuffix(string input, string expected)
    {
        Assert.Equal(expected, VersionFormatter.StripBuildMetadata(input));
    }

    private sealed record VersionResponse(string Version);
}
