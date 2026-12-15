using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;

namespace CalendarApp.Tests.Application;

public class MonthGridViewModelTests
{
    private static EventOccurrenceViewModel Occurrence(string title, DateTime start, DateTime end, bool allDay = false) => new()
    {
        EventId = 1, Title = title, Start = start, End = end, IsAllDay = allDay, CalendarColor = "#112233"
    };

    [Fact]
    public void RangeFor_StartsOnMondayAndEndsOnSunday()
    {
        // December 2026: the 1st is a Tuesday, the 31st a Thursday.
        var (start, end) = MonthGridViewModel.RangeFor(2026, 12);

        Assert.Equal(new DateTime(2026, 11, 30), start);
        Assert.Equal(DayOfWeek.Monday, start.DayOfWeek);
        Assert.Equal(new DateTime(2027, 1, 3).AddDays(1).AddTicks(-1), end);
    }

    [Fact]
    public void RangeFor_MonthStartingOnMondayAndEndingOnSunday_HasNoPadding()
    {
        // June 2026: Monday 1st to Tuesday 30th; February 2027: Monday 1st to Sunday 28th.
        var (start, end) = MonthGridViewModel.RangeFor(2027, 2);

        Assert.Equal(new DateTime(2027, 2, 1), start);
        Assert.Equal(new DateTime(2027, 3, 1).AddTicks(-1), end);
    }

    [Fact]
    public void Build_CreatesFullWeeksAndMarksTodayWeekendAndOutsideDays()
    {
        var grid = MonthGridViewModel.Build(2026, 12, new DateTime(2026, 12, 15, 10, 0, 0), []);

        Assert.Equal(5, grid.Weeks.Count);
        Assert.All(grid.Weeks, w => Assert.Equal(7, w.Count));
        Assert.Single(grid.Days, d => d.IsToday);
        Assert.Equal(new DateTime(2026, 12, 15), grid.Days.Single(d => d.IsToday).Date);
        Assert.False(grid.Weeks[0][0].IsCurrentMonth); // 30 Nov
        Assert.True(grid.Weeks[0][1].IsCurrentMonth);  // 1 Dec
        Assert.All(grid.Days.Where(d => d.Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday), d => Assert.True(d.IsWeekend));
        Assert.Equal(10, grid.Days.Count(d => d.IsWeekend));
    }

    [Fact]
    public void Build_PlacesMultiDayEventOnEveryCoveredDay_AllDayEndIsExclusive()
    {
        // All-day from 10 to 12 Dec: StartDate = midnight of the first day, EndDate = midnight after the last day.
        var allDay = Occurrence("Konferencia", new DateTime(2026, 12, 10), new DateTime(2026, 12, 13), allDay: true);
        var grid = MonthGridViewModel.Build(2026, 12, new DateTime(2026, 12, 1), [allDay]);

        var days = grid.Days.Where(d => d.Events.Count > 0).Select(d => d.Date.Day).ToList();
        Assert.Equal([10, 11, 12], days);
    }

    [Fact]
    public void Build_TimedEventEndingAtMidnightDoesNotTouchNextDay()
    {
        var late = Occurrence("Evening", new DateTime(2026, 12, 10, 20, 0, 0), new DateTime(2026, 12, 11));
        var grid = MonthGridViewModel.Build(2026, 12, new DateTime(2026, 12, 1), [late]);

        Assert.Equal([10], grid.Days.Where(d => d.Events.Count > 0).Select(d => d.Date.Day));
    }

    [Fact]
    public void Build_OrdersAllDayFirstThenByStartTime_AndShowsNeighbouringMonthEvents()
    {
        var evening = Occurrence("Evening", new DateTime(2026, 12, 1, 19, 0, 0), new DateTime(2026, 12, 1, 20, 0, 0));
        var morning = Occurrence("Morning", new DateTime(2026, 12, 1, 8, 0, 0), new DateTime(2026, 12, 1, 9, 0, 0));
        var allDay = Occurrence("All day", new DateTime(2026, 12, 1), new DateTime(2026, 12, 2), allDay: true);
        var november = Occurrence("November", new DateTime(2026, 11, 30, 9, 0, 0), new DateTime(2026, 11, 30, 10, 0, 0));

        var grid = MonthGridViewModel.Build(2026, 12, new DateTime(2026, 12, 1), [evening, morning, allDay, november]);

        Assert.Equal(["All day", "Morning", "Evening"], grid.Days.Single(d => d.Date == new DateTime(2026, 12, 1)).Events.Select(e => e.Title));
        Assert.Single(grid.Weeks[0][0].Events);
    }

    [Fact]
    public void Build_IgnoresOccurrencesOutsideTheGrid()
    {
        var far = Occurrence("Ďaleko", new DateTime(2027, 3, 1, 9, 0, 0), new DateTime(2027, 3, 1, 10, 0, 0));
        var grid = MonthGridViewModel.Build(2026, 12, new DateTime(2026, 12, 1), [far]);

        Assert.All(grid.Days, d => Assert.Empty(d.Events));
    }

    [Theory]
    [InlineData("#FFFFFF", ColorContrast.Dark)]
    [InlineData("#FFD166", ColorContrast.Dark)]
    [InlineData("#2de2e6", ColorContrast.Dark)]
    [InlineData("#000000", ColorContrast.Light)]
    [InlineData("#1A1033", ColorContrast.Light)]
    [InlineData("#6E3560", ColorContrast.Light)]
    [InlineData("#fff", ColorContrast.Dark)]
    [InlineData(null, ColorContrast.Light)]
    [InlineData("not a color", ColorContrast.Light)]
    public void ColorContrast_PicksReadableTextColor(string? background, string expected)
    {
        Assert.Equal(expected, ColorContrast.TextColorFor(background));
    }
}
