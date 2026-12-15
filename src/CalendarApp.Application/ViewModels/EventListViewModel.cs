namespace CalendarApp.Application.ViewModels;

/// <summary>Event occurrences of one month, optionally of one calendar, for the events list page.</summary>
public class EventListViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }

    /// <summary>The calendar the list is filtered to; null means all calendars of the user.</summary>
    public int? CalendarId { get; set; }

    public IReadOnlyList<CalendarListItemViewModel> Calendars { get; set; } = [];

    /// <summary>The local date used to mark "today" in the grid.</summary>
    public DateTime Today { get; set; }

    /// <summary>Occurrences over the whole grid, i.e. including the days of the neighbouring months shown in the first and last week.</summary>
    public IReadOnlyList<EventOccurrenceViewModel> GridOccurrences { get; set; } = [];

    /// <summary>Occurrences that overlap the month itself.</summary>
    public IEnumerable<EventOccurrenceViewModel> Occurrences => GridOccurrences.Where(o => o.Start < NextMonth && o.End >= MonthStart);

    /// <summary>Navigation header; the anchor is today when the month is the current one, else the 1st (so the Week/Day switch lands somewhere sensible).</summary>
    public CalendarHeaderViewModel Header => new()
    {
        Mode = CalendarViewMode.Month,
        Today = Today,
        Anchor = Today.Year == Year && Today.Month == Month ? Today : MonthStart
    };

    public MonthGridViewModel Grid => MonthGridViewModel.Build(Year, Month, Today, GridOccurrences);

    public DateTime MonthStart => new(Year, Month, 1);
    public DateTime PreviousMonth => MonthStart.AddMonths(-1);
    public DateTime NextMonth => MonthStart.AddMonths(1);
}
