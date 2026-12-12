using System.Text;
using Backplane.Modules.Rss.Features.Feed;

namespace Backplane.Modules.Rss.Tests.Features.Feed;

public sealed class FeedParserTests
{
    private const string Rss = """
        <?xml version="1.0"?>
        <rss version="2.0"><channel>
          <title>Example Blog</title>
          <item><title>First</title><link>https://example.com/1</link><pubDate>Wed, 02 Oct 2024 08:00:00 GMT</pubDate></item>
          <item><title>No link</title></item>
        </channel></rss>
        """;

    private const string Atom = """
        <?xml version="1.0" encoding="utf-8"?>
        <feed xmlns="http://www.w3.org/2005/Atom">
          <title>Atom Blog</title>
          <entry>
            <title>Entry</title>
            <link rel="self" href="https://example.com/self"/>
            <link rel="alternate" href="https://example.com/entry"/>
            <updated>2024-10-02T08:00:00Z</updated>
          </entry>
        </feed>
        """;

    [Fact]
    public void Parse_WithRss_ReadsTitleItemsLinksAndDates()
    {
        var feed = ParsedOrFail(Rss);

        Assert.Equal("Example Blog", feed.Title);
        Assert.Equal(2, feed.Items.Count);
        Assert.Equal(new ParsedItem("First", "https://example.com/1", new DateTimeOffset(2024, 10, 2, 8, 0, 0, TimeSpan.Zero)), feed.Items[0]);
        Assert.Equal(new ParsedItem("No link", null, null), feed.Items[1]);
    }

    [Fact]
    public void Parse_WithAtom_ReadsTitleAndPrefersTheAlternateLink()
    {
        var feed = ParsedOrFail(Atom);

        Assert.Equal("Atom Blog", feed.Title);
        var item = Assert.Single(feed.Items);
        Assert.Equal("Entry", item.Title);
        Assert.Equal("https://example.com/entry", item.Link);
        Assert.Equal(new DateTimeOffset(2024, 10, 2, 8, 0, 0, TimeSpan.Zero), item.Published);
    }

    [Fact]
    public void Parse_WithMarkupInTitle_KeepsItAsPlainText()
    {
        var feed = ParsedOrFail("<rss><channel><item><title>&lt;script&gt;alert(1)&lt;/script&gt; &lt;b&gt;hi&lt;/b&gt;</title></item></channel></rss>");

        Assert.Equal("<script>alert(1)</script> <b>hi</b>", Assert.Single(feed.Items).Title);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,hi")]
    [InlineData("/relative/path")]
    [InlineData("ftp://example.com/x")]
    public void Parse_WithNonHttpLink_DropsTheLink(string link)
    {
        var feed = ParsedOrFail($"<rss><channel><item><title>T</title><link>{link}</link></item></channel></rss>");

        Assert.Null(Assert.Single(feed.Items).Link);
    }

    [Theory]
    [InlineData("<rss><channel><item>")]
    [InlineData("not xml")]
    [InlineData("<html><body>hi</body></html>")]
    [InlineData("<?xml version=\"1.0\"?><!DOCTYPE rss [<!ENTITY x SYSTEM \"file:///etc/passwd\">]><rss><channel><item><title>&x;</title></item></channel></rss>")]
    public void Parse_WithMalformedOrUnsupportedInput_ReturnsInvalidFeed(string xml) =>
        Assert.IsType<InvalidFeed>(Parse(xml).Value);

    private static ParsedFeed ParsedOrFail(string xml) => Assert.IsType<ParsedFeed>(Parse(xml).Value);

    private static ParseFeedResult Parse(string xml) => FeedParser.Parse(new MemoryStream(Encoding.UTF8.GetBytes(xml)));
}
