namespace Backplane.Host;

internal static class VersionFormatter
{
    /// <summary>Removes the "+commit" build metadata that SourceLink appends to the informational version.</summary>
    public static string StripBuildMetadata(string informationalVersion)
    {
        var separator = informationalVersion.IndexOf('+', StringComparison.Ordinal);
        return separator >= 0 ? informationalVersion[..separator] : informationalVersion;
    }
}
