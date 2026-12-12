using Backplane.Host.Dashboard;

namespace Backplane.Host.Tests;

public sealed class CacheDurationTests
{
    [Theory]
    [InlineData("30s", 30)]
    [InlineData("15m", 900)]
    [InlineData("2h", 7200)]
    [InlineData("1d", 86400)]
    [InlineData(" 15M ", 900)]
    public void TryParse_WithValidDuration_ReturnsIt(string text, int seconds)
    {
        Assert.True(CacheDuration.TryParse(text, out var duration));
        Assert.Equal(TimeSpan.FromSeconds(seconds), duration);
    }

    [Theory]
    [InlineData("")]
    [InlineData("15")]
    [InlineData("m")]
    [InlineData("0m")]
    [InlineData("-5m")]
    [InlineData("1.5h")]
    [InlineData("soon")]
    [InlineData("15 minutes")]
    public void TryParse_WithInvalidDuration_ReturnsFalse(string text) =>
        Assert.False(CacheDuration.TryParse(text, out _));
}
