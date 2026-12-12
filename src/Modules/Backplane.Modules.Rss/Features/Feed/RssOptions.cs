namespace Backplane.Modules.Rss.Features.Feed;

/// <summary>The <c>Modules:Rss</c> configuration section.</summary>
internal sealed record RssOptions
{
    /// <summary>Allows feeds on loopback, link-local and private-network addresses, such as a feed on a homelab server.</summary>
    public bool AllowPrivateAddresses { get; init; }
}
