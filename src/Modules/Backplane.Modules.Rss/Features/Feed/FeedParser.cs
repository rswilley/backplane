using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace Backplane.Modules.Rss.Features.Feed;

internal sealed record ParsedFeed(string? Title, IReadOnlyList<ParsedItem> Items);

internal sealed record ParsedItem(string Title, string? Link, DateTimeOffset? Published);

internal sealed record InvalidFeed(string Reason);

internal union ParseFeedResult(ParsedFeed, InvalidFeed);

/// <summary>Reads RSS 2.0 and Atom 1.0. The text it returns is plain text: the widget encodes it when rendering.</summary>
internal static class FeedParser
{
    private static readonly XNamespace _atom = "http://www.w3.org/2005/Atom";

    public static ParseFeedResult Parse(Stream xml)
    {
        XDocument document;
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 8_000_000 };
            using var reader = XmlReader.Create(xml, settings);
            document = XDocument.Load(reader);
        }
        catch (XmlException ex)
        {
            return new InvalidFeed($"The feed isn't valid XML: {ex.Message}");
        }

        var root = document.Root;
        return root switch
        {
            { Name.LocalName: "rss", Name.NamespaceName: "" } => ParseRss(root),
            { Name: var name } when name == _atom + "feed" => ParseAtom(root),
            _ => new InvalidFeed("The feed is neither RSS 2.0 nor Atom."),
        };
    }

    private static ParsedFeed ParseRss(XElement root)
    {
        var channel = root.Element("channel");
        var items = (channel?.Elements("item") ?? [])
            .Select(item => new ParsedItem(
                Clean(item.Element("title")?.Value) ?? "(untitled)",
                SafeLink(item.Element("link")?.Value),
                ParseDate(item.Element("pubDate")?.Value)))
            .ToList();
        return new ParsedFeed(Clean(channel?.Element("title")?.Value), items);
    }

    private static ParsedFeed ParseAtom(XElement root)
    {
        var items = root.Elements(_atom + "entry")
            .Select(entry => new ParsedItem(
                Clean(entry.Element(_atom + "title")?.Value) ?? "(untitled)",
                SafeLink(AtomLink(entry)),
                ParseDate(entry.Element(_atom + "published")?.Value ?? entry.Element(_atom + "updated")?.Value)))
            .ToList();
        return new ParsedFeed(Clean(root.Element(_atom + "title")?.Value), items);
    }

    private static string? AtomLink(XElement entry)
    {
        var links = entry.Elements(_atom + "link").ToList();
        var alternate = links.Find(l => l.Attribute("rel") is null or { Value: "alternate" }) ?? links.FirstOrDefault();
        return alternate?.Attribute("href")?.Value;
    }

    private static string? Clean(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static string? SafeLink(string? text) =>
        Uri.TryCreate(text?.Trim(), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" ? uri.AbsoluteUri : null;

    private static DateTimeOffset? ParseDate(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date) ? date : null;
}
