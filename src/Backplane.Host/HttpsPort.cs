namespace Backplane.Host;

internal static class HttpsPort
{
    /// <summary>True when an HTTPS port is configured (<c>HTTPS_PORT</c>, <c>https_port</c>) or the app is bound to an https address.</summary>
    public static bool IsKnown(WebApplication app)
    {
        return !string.IsNullOrWhiteSpace(app.Configuration["HTTPS_PORT"])
            || !string.IsNullOrWhiteSpace(app.Configuration["https_port"])
            || app.Urls.Any(url => url.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
    }
}
