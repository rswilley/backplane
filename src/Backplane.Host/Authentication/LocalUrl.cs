namespace Backplane.Host.Authentication;

/// <summary>Accepts only paths on this site as a sign-in return address, so it can't become an open redirect.</summary>
internal static class LocalUrl
{
    public static string OrHome(string? url) =>
        !string.IsNullOrEmpty(url)
        && url[0] == '/'
        && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))
        && !url.Contains('\r', StringComparison.Ordinal)
        && !url.Contains('\n', StringComparison.Ordinal)
            ? url
            : "/";
}
