using System.Net;
using Microsoft.Extensions.Options;
using IPNetwork = System.Net.IPNetwork;

namespace Backplane.Host.Dashboard;

/// <summary>Fails at startup, naming the value, when a proxy address or network can't be parsed.</summary>
internal sealed class BackplaneOptionsValidator : IValidateOptions<BackplaneOptions>
{
    public ValidateOptionsResult Validate(string? name, BackplaneOptions options)
    {
        var failures = new List<string>();

        failures.AddRange(options.ForwardedHeaders.KnownProxies
            .Where(proxy => !IPAddress.TryParse(proxy, out _))
            .Select(proxy => $"Backplane:ForwardedHeaders:KnownProxies has '{proxy}', which is not an IP address."));

        failures.AddRange(options.ForwardedHeaders.KnownNetworks
            .Where(network => !IPNetwork.TryParse(network, out _))
            .Select(network => $"Backplane:ForwardedHeaders:KnownNetworks has '{network}', which is not a network in CIDR notation."));

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
