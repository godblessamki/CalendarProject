using System.Globalization;

namespace CalendarApp.Application.ViewModels;

public enum CalendarViewMode
{
    Month,
    Week,
    Day
}

/// <summary>Title and previous/next/today anchors shared by the month, week and day views.</summary>
public class CalendarHeaderViewModel
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    public CalendarViewMode Mode { get; init; }

    /// <summary>A day inside the shown period (the 1st for a month that is not the current one); the view switcher keeps it.</summary>
    public DateTime Anchor { get; init; }

    public DateTime Today { get; init; }

    public DateTime Previous => Mode switch
    {
        CalendarViewMode.Month => new DateTime(Anchor.Year, Anchor.Month, 1).AddMonths(-1),
        CalendarViewMode.Week => Anchor.AddDays(-7),
        _ => Anchor.AddDays(-1)
    };

    public DateTime Next => Mode switch
    {
        CalendarViewMode.Month => new DateTime(Anchor.Year, Anchor.Month, 1).AddMonths(1),
        CalendarViewMode.Week => Anchor.AddDays(7),
        _ => Anchor.AddDays(1)
    };

    public bool IsCurrentPeriod => Mode switch
    {
        CalendarViewMode.Month => Anchor.Year == Today.Year && Anchor.Month == Today.Month,
        CalendarViewMode.Week => TimelineViewModel.WeekStart(Anchor) == TimelineViewModel.WeekStart(Today),
        _ => Anchor.Date == Today.Date
    };

    public string Title
    {
        get
        {
            switch (Mode)
            {
                case CalendarViewMode.Month:
                    return Anchor.ToString("MMMM yyyy", English);
                case CalendarViewMode.Week:
                    var start = TimelineViewModel.WeekStart(Anchor);
                    var end = start.AddDays(6);
                    return start.Year == end.Year
                        ? $"{start.ToString("MMMM d", English)} – {end.ToString("MMMM d, yyyy", English)}"
                        : $"{start.ToString("MMMM d, yyyy", English)} – {end.ToString("MMMM d, yyyy", English)}";
                default:
                    return Anchor.ToString("dddd, MMMM d, yyyy", English);
            }
        }
    }
}

/// <summary>The week or day view: calendars for the sidebar and the laid out timeline.</summary>
public class EventTimelinePageViewModel
{
    public required CalendarHeaderViewModel Header { get; init; }
    public IReadOnlyList<CalendarListItemViewModel> Calendars { get; init; } = [];
    public required TimelineViewModel Timeline { get; init; }
}
