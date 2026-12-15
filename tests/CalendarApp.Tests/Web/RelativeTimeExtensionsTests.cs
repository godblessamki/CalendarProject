using CalendarApp.Web.Extensions;

namespace CalendarApp.Tests.Web;

public class RelativeTimeExtensionsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, "just now")]
    [InlineData(30, "just now")]
    [InlineData(5 * 60, "5 min ago")]
    [InlineData(59 * 60, "59 min ago")]
    [InlineData(2 * 3600, "2 h ago")]
    [InlineData(23 * 3600, "23 h ago")]
    [InlineData(-120, "just now")]
    public void ToRelative_RecentTimestamps(int secondsAgo, string expected)
    {
        Assert.Equal(expected, Now.UtcDateTime.AddSeconds(-secondsAgo).ToRelative(Now));
    }

    [Fact]
    public void ToRelative_OlderThanAWeek_IsADate()
    {
        var old = Now.UtcDateTime.AddDays(-30);
        Assert.Equal(new DateTimeOffset(old, TimeSpan.Zero).ToLocalTime().ToString("MMM d, yyyy", System.Globalization.CultureInfo.GetCultureInfo("en-US")), old.ToRelative(Now));
    }

    [Fact]
    public void ToRelative_DaysAgoWithinAWeek()
    {
        Assert.Equal("3 d ago", Now.UtcDateTime.AddDays(-3).ToRelative(Now));
    }
}
