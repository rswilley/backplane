using Backplane.Abstractions;

namespace Backplane.Modules.Rss.Features.Feed;

/// <summary>The merged items of a widget's feeds, newest first, and the feeds that couldn't be read.</summary>
/// <param name="Items">The items, newest first.</param>
/// <param name="FailedFeeds">Display names of the feeds that failed. A feed's URL is never included.</param>
public sealed record RssFeedData(IReadOnlyList<RssItem> Items, IReadOnlyList<string> FailedFeeds) : IWidgetData
{
    public bool IsEmpty => Items.Count == 0 && FailedFeeds.Count == 0;
}

/// <param name="Title">The item title, as plain text.</param>
/// <param name="Link">An absolute http or https URL, or null when the item has no usable link.</param>
/// <param name="FeedTitle">The title of the feed the item came from.</param>
/// <param name="Published">When the item was published, if the feed says.</param>
public sealed record RssItem(string Title, string? Link, string FeedTitle, DateTimeOffset? Published);
