using System.Globalization;

namespace Backplane.Modules.Rss.Features.Feed;

internal static class RelativeTime
{
    public static string Describe(DateTimeOffset? published, DateTimeOffset now)
    {
        if (published is not { } date)
        {
            return "";
        }

        var age = now - date;
        return age switch
        {
            { TotalMinutes: < 1 } => "just now",
            { TotalHours: < 1 } => Plural((int)age.TotalMinutes, "minute"),
            { TotalDays: < 1 } => Plural((int)age.TotalHours, "hour"),
            { TotalDays: < 30 } => Plural((int)age.TotalDays, "day"),
            _ => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        };
    }

    private static string Plural(int count, string unit) => $"{count} {unit}{(count == 1 ? "" : "s")} ago";
}
