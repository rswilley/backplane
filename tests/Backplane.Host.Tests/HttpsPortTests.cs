using Microsoft.Extensions.Configuration;

namespace Backplane.Host.Tests;

public sealed class HttpsPortTests
{
    [Theory]
    [InlineData("urls", "https://localhost:7000;http://localhost:5000", true)]
    [InlineData("urls", "http://localhost:5000; HTTPS://localhost:7000", true)]
    [InlineData("urls", "http://+:8080", false)]
    [InlineData("https_ports", "8443", true)]
    [InlineData("HTTPS_PORT", "443", true)]
    [InlineData("https_port", "443", true)]
    public void IsKnown_ReadsConfiguration(string key, string value, bool expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = value })
            .Build();

        Assert.Equal(expected, HttpsPort.IsKnown(configuration));
    }

    [Fact]
    public void IsKnown_WithoutAnySetting_IsFalse()
    {
        var configuration = new ConfigurationBuilder().Build();

        Assert.False(HttpsPort.IsKnown(configuration));
    }
}
