namespace CalendarApp.Web.Extensions;

/// <summary>Short Slovak relative times for notifications ("pred 5 min", "včera", a date for older ones).</summary>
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
            return "práve teraz";
        }

        if (age < TimeSpan.FromHours(1))
        {
            return $"pred {(int)age.TotalMinutes} min";
        }

        if (age < TimeSpan.FromHours(24))
        {
            return $"pred {(int)age.TotalHours} h";
        }

        var localThen = then.ToLocalTime();
        var localNow = now.ToLocalTime();
        if (localThen.Date == localNow.Date.AddDays(-1))
        {
            return "včera";
        }

        return age < TimeSpan.FromDays(7)
            ? $"pred {(int)age.TotalDays} d"
            : localThen.ToString("d.M.yyyy");
    }
}
