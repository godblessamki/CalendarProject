using CalendarApp.Application.ViewModels;

namespace CalendarApp.Tests.Application;

public class TimelineViewModelTests
{
    private static EventOccurrenceViewModel Occurrence(string title, DateTime start, DateTime end, bool allDay = false) => new()
    {
        EventId = 1, Title = title, Start = start, End = end, IsAllDay = allDay
    };

    private static readonly DateTime Day = new(2026, 12, 15);

    [Theory]
    [InlineData("2026-12-14", "2026-12-14")] // Monday
    [InlineData("2026-12-20", "2026-12-14")] // Sunday belongs to the week that started Monday the 14th
    [InlineData("2026-12-15", "2026-12-14")]
    public void WeekStart_IsTheMonday(string date, string expected)
    {
        Assert.Equal(DateTime.Parse(expected), TimelineViewModel.WeekStart(DateTime.Parse(date)));
    }

    [Fact]
    public void Build_PositionsTimedEventByMinutes()
    {
        var model = TimelineViewModel.Build(Day, 1, Day.AddHours(12), [Occurrence("Obed", Day.AddHours(12), Day.AddHours(13))]);

        var item = Assert.Single(model.Days[0].Items);
        Assert.Equal(50, item.TopPercent, 6);
        Assert.Equal(100.0 / 24, item.HeightPercent, 6);
        Assert.Equal(1, item.Columns);
        Assert.Equal(50, model.NowPercent!.Value, 6);
    }

    [Fact]
    public void Build_SeparatesAllDayAndClipsMultiDayTimedEventsToTheDay()
    {
        var allDay = Occurrence("Sviatok", Day, Day.AddDays(1), allDay: true);
        var overnight = Occurrence("Overnight", Day.AddHours(22), Day.AddDays(1).AddHours(2));

        var model = TimelineViewModel.Build(Day, 2, Day, [allDay, overnight]);

        Assert.Equal("Sviatok", Assert.Single(model.Days[0].AllDay).Title);
        Assert.Empty(model.Days[1].AllDay);
        var first = Assert.Single(model.Days[0].Items);
        Assert.Equal(100.0, first.TopPercent + first.HeightPercent, 6); // clipped at midnight
        var second = Assert.Single(model.Days[1].Items);
        Assert.Equal(0, second.TopPercent, 6);
        Assert.Equal(2.0 / 24 * 100, second.HeightPercent, 6);
    }

    [Fact]
    public void Build_OverlappingEventsShareColumns_NonOverlappingDoNot()
    {
        var a = Occurrence("A", Day.AddHours(9), Day.AddHours(11));
        var b = Occurrence("B", Day.AddHours(10), Day.AddHours(12));
        var c = Occurrence("C", Day.AddHours(10), Day.AddHours(10.5));
        var later = Occurrence("D", Day.AddHours(14), Day.AddHours(15));

        var items = TimelineViewModel.Build(Day, 1, Day, [a, b, c, later]).Days[0].Items.ToDictionary(i => i.Occurrence.Title);

        Assert.All(new[] { "A", "B", "C" }, t => Assert.Equal(3, items[t].Columns));
        Assert.Equal(3, new[] { "A", "B", "C" }.Select(t => items[t].Column).Distinct().Count());
        Assert.Equal(1, items["D"].Columns);
        Assert.Equal(0, items["D"].Column);
    }

    [Fact]
    public void Build_TinyEventGetsMinimumHeight_AndStaysInsideTheDay()
    {
        var tiny = Occurrence("Hovor", Day.AddHours(23).AddMinutes(58), Day.AddHours(23).AddMinutes(59));

        var item = Assert.Single(TimelineViewModel.Build(Day, 1, Day, [tiny]).Days[0].Items);

        Assert.Equal(TimelineViewModel.MinimumMinutes / 1440.0 * 100, item.HeightPercent, 6);
        Assert.True(item.TopPercent + item.HeightPercent <= 100.000001);
    }

    [Fact]
    public void Build_MarksTodayAndWeekend_NowOnlyWhenTodayVisible()
    {
        var week = TimelineViewModel.Build(new DateTime(2026, 12, 14), 7, new DateTime(2026, 12, 19, 18, 0, 0), []);
        Assert.Equal(new DateTime(2026, 12, 19), week.Days.Single(d => d.IsToday).Date);
        Assert.Equal(2, week.Days.Count(d => d.IsWeekend));
        Assert.Equal(75, week.NowPercent!.Value, 6);

        var other = TimelineViewModel.Build(new DateTime(2026, 12, 14), 7, new DateTime(2026, 12, 30, 18, 0, 0), []);
        Assert.Null(other.NowPercent);
    }
}
