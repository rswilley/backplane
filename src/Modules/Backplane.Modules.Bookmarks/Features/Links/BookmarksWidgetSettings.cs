using System.ComponentModel.DataAnnotations;

namespace Backplane.Modules.Bookmarks.Features.Links;

public sealed record BookmarksWidgetSettings
{
    public IReadOnlyList<Bookmark> Links { get; init; } = [];
}

public sealed record Bookmark
{
    [Required]
    public string? Title { get; init; }

    [Required, HttpUrl]
    public string? Url { get; init; }
}
