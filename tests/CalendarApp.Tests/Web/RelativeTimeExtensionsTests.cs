using CalendarApp.Web.Extensions;

namespace CalendarApp.Tests.Web;

public class RelativeTimeExtensionsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, "práve teraz")]
    [InlineData(30, "práve teraz")]
    [InlineData(5 * 60, "pred 5 min")]
    [InlineData(59 * 60, "pred 59 min")]
    [InlineData(2 * 3600, "pred 2 h")]
    [InlineData(23 * 3600, "pred 23 h")]
    [InlineData(-120, "práve teraz")]
    public void ToRelative_RecentTimestamps(int secondsAgo, string expected)
    {
        Assert.Equal(expected, Now.UtcDateTime.AddSeconds(-secondsAgo).ToRelative(Now));
    }

    [Fact]
    public void ToRelative_OlderThanAWeek_IsADate()
    {
        var old = Now.UtcDateTime.AddDays(-30);
        Assert.Equal(new DateTimeOffset(old, TimeSpan.Zero).ToLocalTime().ToString("d.M.yyyy"), old.ToRelative(Now));
    }

    [Fact]
    public void ToRelative_DaysAgoWithinAWeek()
    {
        Assert.Equal("pred 3 d", Now.UtcDateTime.AddDays(-3).ToRelative(Now));
    }
}
