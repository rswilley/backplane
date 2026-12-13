using Backplane.Host.Dashboard;

namespace Backplane.Host.Tests;

public sealed class BackplaneOptionsValidatorTests
{
    private readonly BackplaneOptionsValidator _validator = new();

    [Fact]
    public void Validate_WithValidProxiesAndNetworks_Succeeds()
    {
        var options = Options(["172.18.0.2", "::1"], ["172.16.0.0/12"]);

        Assert.True(_validator.Validate(null, options).Succeeded);
    }

    [Fact]
    public void Validate_WithBadProxy_FailsNamingTheValue()
    {
        var result = _validator.Validate(null, Options(["not-an-ip"], []));

        Assert.True(result.Failed);
        Assert.Contains("not-an-ip", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_WithBadNetwork_FailsNamingTheValue()
    {
        var result = _validator.Validate(null, Options([], ["10.0.0.0/99"]));

        Assert.True(result.Failed);
        Assert.Contains("10.0.0.0/99", result.FailureMessage, StringComparison.Ordinal);
    }

    private static BackplaneOptions Options(string[] proxies, string[] networks) => new()
    {
        ForwardedHeaders = new ForwardedHeadersSettings { KnownProxies = proxies, KnownNetworks = networks },
    };
}
