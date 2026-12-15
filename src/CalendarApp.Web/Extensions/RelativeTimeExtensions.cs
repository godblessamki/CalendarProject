namespace CalendarApp.Web.Extensions;

/// <summary>Short relative times for notifications ("5 min ago", "yesterday", a date for older ones).</summary>
public static class RelativeTimeExtensions
{
    /// <param name="utc">A UTC timestamp (notifications store UTC).</param>
    /// <param name="now">The current time.</param>
    public static string ToRelative(this DateTime utc, DateTimeOffset now)
    {
        var then = new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc));
        var age = now - then;

        if (age < TimeSpan.Zero)
        {
            age = TimeSpan.Zero;
        }

        if (age < TimeSpan.FromMinutes(1))
        {
            return "just now";
        }

        if (age < TimeSpan.FromHours(1))
        {
            return $"{(int)age.TotalMinutes} min ago";
        }

        if (age < TimeSpan.FromHours(24))
        {
            return $"{(int)age.TotalHours} h ago";
        }

        var localThen = then.ToLocalTime();
        var localNow = now.ToLocalTime();
        if (localThen.Date == localNow.Date.AddDays(-1))
        {
            return "yesterday";
        }

        return age < TimeSpan.FromDays(7)
            ? $"{(int)age.TotalDays} d ago"
            : localThen.ToString("MMM d, yyyy");
    }
}
