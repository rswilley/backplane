namespace Backplane.Host;

internal static class HttpsPort
{
    /// <summary>
    /// True when an HTTPS port is configured (<c>HTTPS_PORT</c>, <c>https_port</c>, <c>https_ports</c>) or the
    /// configured <c>urls</c> contain an https address. Kestrel fills <c>app.Urls</c> only once the app has started,
    /// so this reads configuration instead.
    /// </summary>
    public static bool IsKnown(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return !string.IsNullOrWhiteSpace(configuration["HTTPS_PORT"])
            || !string.IsNullOrWhiteSpace(configuration["https_port"])
            || !string.IsNullOrWhiteSpace(configuration["https_ports"])
            || HasHttpsUrl(configuration["urls"]);
    }

    private static bool HasHttpsUrl(string? urls)
    {
        return urls is not null
            && urls.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Any(url => url.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
    }
}
