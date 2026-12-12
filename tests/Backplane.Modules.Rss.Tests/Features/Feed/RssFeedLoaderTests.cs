using System.Net;
using System.Text;
using Backplane.Modules.Rss.Features.Feed;
using Microsoft.Extensions.Logging.Abstractions;

namespace Backplane.Modules.Rss.Tests.Features.Feed;

public sealed class RssFeedLoaderTests
{
    [Fact]
    public async Task LoadAsync_WithTwoFeeds_MergesNewestFirstAndAppliesTheLimit()
    {
        var loader = LoaderFor(new Dictionary<string, Func<HttpResponseMessage>>
        {
            ["https://a.example/feed"] = () => Xml(RssWith("Old A", "Mon, 01 Jul 2024 10:00:00 GMT", "Newest A", "Wed, 02 Oct 2024 10:00:00 GMT")),
            ["https://b.example/feed"] = () => Xml(RssWith("Middle B", "Tue, 01 Oct 2024 10:00:00 GMT")),
        });

        var data = await loader.LoadAsync(Settings(2, ("https://a.example/feed", "A"), ("https://b.example/feed", null)), TestContext.Current.CancellationToken);

        Assert.Equal(["Newest A", "Middle B"], data.Items.Select(i => i.Title));
        Assert.Equal(["A", "Blog"], data.Items.Select(i => i.FeedTitle));
        Assert.Empty(data.FailedFeeds);
    }

    [Fact]
    public async Task LoadAsync_WhenOneFeedReturnsAnHttpError_KeepsTheOthersAndNamesTheFailure()
    {
        var loader = LoaderFor(new Dictionary<string, Func<HttpResponseMessage>>
        {
            ["https://a.example/feed"] = () => new HttpResponseMessage(HttpStatusCode.InternalServerError),
            ["https://b.example/feed"] = () => Xml(RssWith("Fine", "Tue, 01 Oct 2024 10:00:00 GMT")),
        });

        var data = await loader.LoadAsync(Settings(10, ("https://a.example/feed", "Broken"), ("https://b.example/feed", "Good")), TestContext.Current.CancellationToken);

        Assert.Equal("Fine", Assert.Single(data.Items).Title);
        Assert.Equal(["Broken"], data.FailedFeeds);
    }

    [Fact]
    public async Task LoadAsync_WhenOneFeedIsInvalidXml_KeepsTheOthersAndNamesTheFailure()
    {
        var loader = LoaderFor(new Dictionary<string, Func<HttpResponseMessage>>
        {
            ["https://a.example/feed"] = () => Xml("<rss><channel>"),
            ["https://b.example/feed"] = () => Xml(RssWith("Fine", "Tue, 01 Oct 2024 10:00:00 GMT")),
        });

        var data = await loader.LoadAsync(Settings(10, ("https://a.example/feed", "Bad XML"), ("https://b.example/feed", "Good")), TestContext.Current.CancellationToken);

        Assert.Single(data.Items);
        Assert.Equal(["Bad XML"], data.FailedFeeds);
    }

    [Fact]
    public async Task LoadAsync_WhenOneFeedTimesOut_KeepsTheOthersAndNamesTheFailure()
    {
        var loader = LoaderFor(new Dictionary<string, Func<HttpResponseMessage>>
        {
            ["https://a.example/feed"] = () => throw new TaskCanceledException("timed out", new TimeoutException()),
            ["https://b.example/feed"] = () => Xml(RssWith("Fine", "Tue, 01 Oct 2024 10:00:00 GMT")),
        });

        var data = await loader.LoadAsync(Settings(10, ("https://a.example/feed", "Slow"), ("https://b.example/feed", "Good")), TestContext.Current.CancellationToken);

        Assert.Single(data.Items);
        Assert.Equal(["Slow"], data.FailedFeeds);
    }

    [Fact]
    public async Task LoadAsync_WhenTheCallerCancels_Throws()
    {
        var loader = LoaderFor(new Dictionary<string, Func<HttpResponseMessage>>());
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => loader.LoadAsync(Settings(10, ("https://a.example/feed", null)), cancelled.Token));
    }

    [Fact]
    public async Task LoadAsync_WithResponseBodyOverTheLimit_ThrowsSoTheHostKeepsOldData()
    {
        var padding = new string('x', RssFeedLoader.MaxResponseBytes);
        var loader = LoaderFor(new Dictionary<string, Func<HttpResponseMessage>>
        {
            ["https://a.example/feed"] = () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new MemoryStream(Encoding.UTF8.GetBytes($"<rss><channel><title>{padding}</title></channel></rss>"))) },
        });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => loader.LoadAsync(Settings(10, ("https://a.example/feed", "Huge")), TestContext.Current.CancellationToken));

        Assert.Contains("Huge", ex.Message);
    }

    [Fact]
    public async Task LoadAsync_WithDeclaredContentLengthOverTheLimit_ThrowsSoTheHostKeepsOldData()
    {
        var loader = LoaderFor(new Dictionary<string, Func<HttpResponseMessage>>
        {
            ["https://a.example/feed"] = () =>
            {
                var response = Xml(RssWith("Small", "Tue, 01 Oct 2024 10:00:00 GMT"));
                response.Content.Headers.ContentLength = RssFeedLoader.MaxResponseBytes + 1L;
                return response;
            },
        });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => loader.LoadAsync(Settings(10, ("https://a.example/feed", "Liar")), TestContext.Current.CancellationToken));

        Assert.Contains("Liar", ex.Message);
    }

    [Fact]
    public async Task LoadAsync_WhenTheHandlerRefusesAPrivateAddress_ThrowsSoTheHostKeepsOldData()
    {
        var loader = LoaderFor(new Dictionary<string, Func<HttpResponseMessage>>
        {
            ["http://10.0.0.5/feed"] = () => throw new HttpRequestException("'10.0.0.5' isn't a public address."),
        });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => loader.LoadAsync(Settings(10, ("http://10.0.0.5/feed", "Internal")), TestContext.Current.CancellationToken));

        Assert.Contains("Internal", ex.Message);
    }

    [Fact]
    public async Task LoadAsync_WithMarkupInATitle_ReturnsItUnchangedAsText()
    {
        var loader = LoaderFor(new Dictionary<string, Func<HttpResponseMessage>>
        {
            ["https://a.example/feed"] = () => Xml("<rss><channel><item><title>&lt;img src=x onerror=alert(1)&gt;</title><link>javascript:alert(1)</link></item></channel></rss>"),
        });

        var data = await loader.LoadAsync(Settings(10, ("https://a.example/feed", "A")), TestContext.Current.CancellationToken);

        var item = Assert.Single(data.Items);
        Assert.Equal("<img src=x onerror=alert(1)>", item.Title);
        Assert.Null(item.Link);
    }

    private static RssFeedLoader LoaderFor(Dictionary<string, Func<HttpResponseMessage>> responses) =>
        new(new HttpClient(new StubHandler(responses)), NullLogger<RssFeedLoader>.Instance);

    private static RssWidgetSettings Settings(int limit, params (string Url, string? Title)[] feeds) =>
        new() { Limit = limit, Feeds = [.. feeds.Select(f => new RssFeedSettings { Url = f.Url, Title = f.Title })] };

    private static HttpResponseMessage Xml(string xml) =>
        new(HttpStatusCode.OK) { Content = new StringContent(xml, Encoding.UTF8, "application/xml") };

    private static string RssWith(params string[] titleAndDatePairs)
    {
        var items = new StringBuilder();
        for (var i = 0; i < titleAndDatePairs.Length; i += 2)
        {
            items.Append(System.Globalization.CultureInfo.InvariantCulture, $"<item><title>{titleAndDatePairs[i]}</title><link>https://example.com/{i}</link><pubDate>{titleAndDatePairs[i + 1]}</pubDate></item>");
        }

        return $"<rss version=\"2.0\"><channel><title>Blog</title>{items}</channel></rss>";
    }

    private sealed class StubHandler(Dictionary<string, Func<HttpResponseMessage>> responses) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(responses[request.RequestUri!.AbsoluteUri]());
        }
    }
}
