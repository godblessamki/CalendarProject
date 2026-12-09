namespace CalendarApp.Application.ViewModels;

/// <summary>Event occurrences of one month, optionally of one calendar, for the events list page.</summary>
public class EventListViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }

    /// <summary>The calendar the list is filtered to; null means all calendars of the user.</summary>
    public int? CalendarId { get; set; }

    public IReadOnlyList<CalendarListItemViewModel> Calendars { get; set; } = [];
    public IReadOnlyList<EventOccurrenceViewModel> Occurrences { get; set; } = [];

    public DateTime MonthStart => new(Year, Month, 1);
    public DateTime PreviousMonth => MonthStart.AddMonths(-1);
    public DateTime NextMonth => MonthStart.AddMonths(1);
}
