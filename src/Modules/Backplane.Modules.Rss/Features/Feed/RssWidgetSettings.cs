using System.ComponentModel.DataAnnotations;

namespace Backplane.Modules.Rss.Features.Feed;

public sealed record RssWidgetSettings : IValidatableObject
{
    public IReadOnlyList<RssFeedSettings> Feeds { get; init; } = [];

    [Range(1, 50)]
    public int Limit { get; init; } = 10;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Feeds.Count == 0)
        {
            yield return new ValidationResult("At least one feed is required.", [nameof(Feeds)]);
        }
    }
}

public sealed record RssFeedSettings
{
    [Required, HttpUrl]
    public string? Url { get; init; }

    public string? Title { get; init; }
}
