using Backplane.Abstractions;
using Microsoft.Extensions.Logging;

namespace Backplane.Modules.Rss.Features.Feed;

/// <summary>Fetches a widget's feeds and merges their items, newest first.</summary>
internal sealed class RssFeedLoader(HttpClient http, ILogger<RssFeedLoader> logger) : IWidgetLoader<RssWidgetSettings, RssFeedData>
{
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(15);

    public const int MaxResponseBytes = 2 * 1024 * 1024;

    public async Task<RssFeedData> LoadAsync(RssWidgetSettings settings, CancellationToken cancellationToken)
    {
        var results = await Task.WhenAll(settings.Feeds.Select(feed => LoadFeedAsync(feed, cancellationToken)));

        var items = results
            .SelectMany(r => r.Items)
            .OrderByDescending(i => i.Published ?? DateTimeOffset.MinValue)
            .Take(settings.Limit)
            .ToList();
        var failed = results.Where(r => r.Failed).Select(r => r.Name).ToList();
        if (failed.Count == results.Length)
        {
            // Throwing lets the host keep the last good items and show its couldn't-refresh note.
            throw new InvalidOperationException($"None of the feeds could be read: {string.Join(", ", failed)}.");
        }

        return new RssFeedData(items, failed);
    }

    private async Task<FeedResult> LoadFeedAsync(RssFeedSettings feed, CancellationToken cancellationToken)
    {
        var uri = new Uri(feed.Url!);
        var name = string.IsNullOrWhiteSpace(feed.Title) ? uri.Host : feed.Title;
        try
        {
            using var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            using var body = await ReadLimitedAsync(response.Content, cancellationToken);

            return FeedParser.Parse(body) switch
            {
                ParsedFeed parsed => Read(feed, parsed, name),
                InvalidFeed invalid => Failed(name, uri, invalid.Reason),
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidDataException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return Failed(name, uri, ex.Message);
        }
    }

    private static FeedResult Read(RssFeedSettings feed, ParsedFeed parsed, string name)
    {
        var title = string.IsNullOrWhiteSpace(feed.Title) ? parsed.Title ?? name : feed.Title;
        return new FeedResult(name, false, parsed.Items.Select(i => new RssItem(i.Title, i.Link, title, i.Published)).ToList());
    }

    private FeedResult Failed(string name, Uri uri, string reason)
    {
        logger.LogWarning("Feed from {Host} couldn't be read: {Reason}", uri.Host, reason);
        return new FeedResult(name, true, []);
    }

    private static async Task<MemoryStream> ReadLimitedAsync(HttpContent content, CancellationToken cancellationToken)
    {
        if (content.Headers.ContentLength > MaxResponseBytes)
        {
            throw new InvalidDataException("The response is larger than the size limit.");
        }

        var buffer = new MemoryStream();
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxResponseBytes)
            {
                await buffer.DisposeAsync();
                throw new InvalidDataException("The response is larger than the size limit.");
            }

            buffer.Write(chunk, 0, read);
        }

        buffer.Position = 0;
        return buffer;
    }

    private sealed record FeedResult(string Name, bool Failed, IReadOnlyList<RssItem> Items);
}
