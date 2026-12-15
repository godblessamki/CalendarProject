namespace CalendarApp.Application.ViewModels;

/// <summary>One day cell of the month grid.</summary>
public class MonthDayViewModel
{
    public DateTime Date { get; set; }
    public bool IsToday { get; set; }
    public bool IsCurrentMonth { get; set; }
    public bool IsWeekend { get; set; }
    public IReadOnlyList<EventOccurrenceViewModel> Events { get; set; } = [];
}

/// <summary>A month as full Monday-to-Sunday weeks, with the occurrences placed on the days they cover.</summary>
public class MonthGridViewModel
{
    public IReadOnlyList<IReadOnlyList<MonthDayViewModel>> Weeks { get; set; } = [];

    public IEnumerable<MonthDayViewModel> Days => Weeks.SelectMany(w => w);

    /// <summary>First and last instant covered by the grid (Monday before/at the 1st to the end of the Sunday after/at the last day).</summary>
    public static (DateTime Start, DateTime End) RangeFor(int year, int month)
    {
        var first = new DateTime(year, month, 1);
        var start = first.AddDays(-(((int)first.DayOfWeek + 6) % 7));
        var lastOfMonth = first.AddMonths(1).AddDays(-1);
        var end = lastOfMonth.AddDays(6 - (((int)lastOfMonth.DayOfWeek + 6) % 7)).AddDays(1).AddTicks(-1);
        return (start, end);
    }

    public static MonthGridViewModel Build(int year, int month, DateTime today, IEnumerable<EventOccurrenceViewModel> occurrences)
    {
        var (start, end) = RangeFor(year, month);
        var byDay = new Dictionary<DateTime, List<EventOccurrenceViewModel>>();

        foreach (var occurrence in occurrences)
        {
            // End is exclusive for all-day events (midnight after the last day); a timed event ending exactly at midnight does not touch that day.
            var lastDay = occurrence.End > occurrence.Start ? occurrence.End.AddTicks(-1).Date : occurrence.Start.Date;
            for (var day = occurrence.Start.Date; day <= lastDay && day <= end; day = day.AddDays(1))
            {
                if (day < start)
                {
                    continue;
                }

                if (!byDay.TryGetValue(day, out var list))
                {
                    byDay[day] = list = [];
                }
                list.Add(occurrence);
            }
        }

        var weeks = new List<IReadOnlyList<MonthDayViewModel>>();
        for (var weekStart = start; weekStart < end; weekStart = weekStart.AddDays(7))
        {
            var days = new List<MonthDayViewModel>();
            for (var i = 0; i < 7; i++)
            {
                var date = weekStart.AddDays(i);
                byDay.TryGetValue(date, out var events);
                days.Add(new MonthDayViewModel
                {
                    Date = date,
                    IsToday = date == today.Date,
                    IsCurrentMonth = date.Month == month && date.Year == year,
                    IsWeekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
                    Events = events?
                        .OrderByDescending(e => e.IsAllDay || e.Start.Date < date)
                        .ThenBy(e => e.Start)
                        .ThenBy(e => e.Title, StringComparer.CurrentCultureIgnoreCase)
                        .ToList() ?? []
                });
            }
            weeks.Add(days);
        }

        return new MonthGridViewModel { Weeks = weeks };
    }
}
