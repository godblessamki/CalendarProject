namespace CalendarApp.Application.ViewModels;

/// <summary>A timed event placed in a day column of the week/day view.</summary>
public class TimelineItemViewModel
{
    public EventOccurrenceViewModel Occurrence { get; set; } = new();

    /// <summary>Top edge as a percentage of the 24-hour day.</summary>
    public double TopPercent { get; set; }

    public double HeightPercent { get; set; }

    /// <summary>Column index within a group of overlapping events, and the number of columns of that group.</summary>
    public int Column { get; set; }
    public int Columns { get; set; } = 1;
}

public class TimelineDayViewModel
{
    public DateTime Date { get; set; }
    public bool IsToday { get; set; }
    public bool IsWeekend { get; set; }
    public IReadOnlyList<EventOccurrenceViewModel> AllDay { get; set; } = [];
    public IReadOnlyList<TimelineItemViewModel> Items { get; set; } = [];
}

/// <summary>One day or seven days (Monday to Sunday) of events, laid out on a 24-hour axis.</summary>
public class TimelineViewModel
{
    /// <summary>Shortest block drawn, so a 5-minute event stays clickable.</summary>
    public const int MinimumMinutes = 25;

    public IReadOnlyList<TimelineDayViewModel> Days { get; set; } = [];

    /// <summary>Position of the current time as a percentage of the day; null when today is not shown.</summary>
    public double? NowPercent { get; set; }

    public static DateTime WeekStart(DateTime date) => date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    public static TimelineViewModel Build(DateTime firstDay, int dayCount, DateTime now, IEnumerable<EventOccurrenceViewModel> occurrences)
    {
        var list = occurrences.ToList();
        var days = new List<TimelineDayViewModel>();

        for (var i = 0; i < dayCount; i++)
        {
            var date = firstDay.Date.AddDays(i);
            var dayEnd = date.AddDays(1);
            var covering = list.Where(o => o.Start < dayEnd && (o.End > date || o.Start >= date && o.Start == o.End)).ToList();

            var allDay = covering.Where(o => o.IsAllDay).OrderBy(o => o.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
            var timed = covering.Where(o => !o.IsAllDay).Select(o =>
            {
                var start = o.Start < date ? date : o.Start;
                var end = o.End > dayEnd ? dayEnd : o.End;
                var minutes = Math.Max((end - start).TotalMinutes, MinimumMinutes);
                var top = (start - date).TotalMinutes;
                if (top + minutes > 1440)
                {
                    top = 1440 - minutes;
                }

                return new TimelineItemViewModel
                {
                    Occurrence = o,
                    TopPercent = top / 1440 * 100,
                    HeightPercent = minutes / 1440 * 100
                };
            }).OrderBy(t => t.TopPercent).ThenBy(t => t.Occurrence.Title).ToList();

            LayOutOverlaps(timed);

            days.Add(new TimelineDayViewModel
            {
                Date = date,
                IsToday = date == now.Date,
                IsWeekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
                AllDay = allDay,
                Items = timed
            });
        }

        return new TimelineViewModel
        {
            Days = days,
            NowPercent = days.Any(d => d.IsToday) ? (now - now.Date).TotalMinutes / 1440 * 100 : null
        };
    }

    /// <summary>Greedy column assignment: events that overlap in time share the width of the day column side by side.</summary>
    private static void LayOutOverlaps(List<TimelineItemViewModel> items)
    {
        var cluster = new List<TimelineItemViewModel>();
        var columnEnds = new List<double>();
        var clusterEnd = double.MinValue;

        void Flush()
        {
            foreach (var item in cluster)
            {
                item.Columns = columnEnds.Count;
            }

            cluster.Clear();
            columnEnds.Clear();
        }

        foreach (var item in items)
        {
            if (cluster.Count > 0 && item.TopPercent >= clusterEnd)
            {
                Flush();
            }

            var column = columnEnds.FindIndex(end => end <= item.TopPercent);
            if (column < 0)
            {
                column = columnEnds.Count;
                columnEnds.Add(0);
            }

            columnEnds[column] = item.TopPercent + item.HeightPercent;
            item.Column = column;
            clusterEnd = cluster.Count == 0 ? columnEnds[column] : Math.Max(clusterEnd, columnEnds[column]);
            cluster.Add(item);
        }

        Flush();
    }
}
