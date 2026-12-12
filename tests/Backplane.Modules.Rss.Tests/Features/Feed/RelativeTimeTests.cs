using Backplane.Modules.Rss.Features.Feed;

namespace Backplane.Modules.Rss.Tests.Features.Feed;

public sealed class RelativeTimeTests
{
    private static readonly DateTimeOffset _now = new(2024, 10, 2, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(10, "just now")]
    [InlineData(60, "1 minute ago")]
    [InlineData(5 * 60, "5 minutes ago")]
    [InlineData(3600, "1 hour ago")]
    [InlineData(3 * 3600, "3 hours ago")]
    [InlineData(2 * 86400, "2 days ago")]
    [InlineData(-300, "just now")]
    [InlineData(60 * 86400, "2024-08-03")]
    public void Describe_WithAge_ReturnsRelativeText(int secondsAgo, string expected) =>
        Assert.Equal(expected, RelativeTime.Describe(_now.AddSeconds(-secondsAgo), _now));

    [Fact]
    public void Describe_WithoutDate_ReturnsEmpty() =>
        Assert.Equal("", RelativeTime.Describe(null, _now));
}
