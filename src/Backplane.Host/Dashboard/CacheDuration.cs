using System.Globalization;
using System.Text.RegularExpressions;

namespace Backplane.Host.Dashboard;

/// <summary>Parses the <c>cache</c> value of a widget block: a whole number and a unit, such as <c>30s</c>, <c>15m</c>, <c>2h</c> or <c>1d</c>.</summary>
internal static partial class CacheDuration
{
    [GeneratedRegex(@"^(?<n>\d{1,6})(?<unit>[smhd])$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern { get; }

    public static bool TryParse(string? text, out TimeSpan duration)
    {
        duration = default;
        var match = Pattern.Match(text?.Trim().ToLowerInvariant() ?? "");
        if (!match.Success)
        {
            return false;
        }

        var number = int.Parse(match.Groups["n"].Value, CultureInfo.InvariantCulture);
        if (number == 0)
        {
            return false;
        }

        duration = match.Groups["unit"].Value switch
        {
            "s" => TimeSpan.FromSeconds(number),
            "m" => TimeSpan.FromMinutes(number),
            "h" => TimeSpan.FromHours(number),
            _ => TimeSpan.FromDays(number),
        };
        return true;
    }
}
