using CalendarApp.Application.ViewModels;

namespace CalendarApp.Tests.Application;

public class CalendarHeaderViewModelTests
{
    private static CalendarHeaderViewModel Header(CalendarViewMode mode, string anchor, string today = "2026-12-15") => new()
    {
        Mode = mode, Anchor = DateTime.Parse(anchor), Today = DateTime.Parse(today)
    };

    [Fact]
    public void PreviousAndNext_StepByTheUnitOfTheView()
    {
        Assert.Equal(new DateTime(2026, 11, 1), Header(CalendarViewMode.Month, "2026-12-15").Previous);
        Assert.Equal(new DateTime(2027, 1, 1), Header(CalendarViewMode.Month, "2026-12-15").Next);
        Assert.Equal(new DateTime(2026, 12, 8), Header(CalendarViewMode.Week, "2026-12-15").Previous);
        Assert.Equal(new DateTime(2026, 12, 16), Header(CalendarViewMode.Day, "2026-12-15").Next);
    }

    [Fact]
    public void IsCurrentPeriod_IsPerView()
    {
        Assert.True(Header(CalendarViewMode.Month, "2026-12-01").IsCurrentPeriod);
        Assert.True(Header(CalendarViewMode.Week, "2026-12-20").IsCurrentPeriod); // Sunday of the same week
        Assert.False(Header(CalendarViewMode.Week, "2026-12-21").IsCurrentPeriod);
        Assert.False(Header(CalendarViewMode.Day, "2026-12-16").IsCurrentPeriod);
    }

    [Fact]
    public void Title_IsEnglish()
    {
        Assert.Equal("December 2026", Header(CalendarViewMode.Month, "2026-12-15").Title);
        Assert.Equal("December 14 – December 20, 2026", Header(CalendarViewMode.Week, "2026-12-15").Title);
        Assert.Equal("December 28, 2026 – January 3, 2027", Header(CalendarViewMode.Week, "2026-12-30").Title);
        Assert.Equal("Tuesday, December 15, 2026", Header(CalendarViewMode.Day, "2026-12-15").Title);
    }
}
