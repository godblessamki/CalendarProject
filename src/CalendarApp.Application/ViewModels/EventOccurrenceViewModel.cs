namespace CalendarApp.Application.ViewModels;

/// <summary>
/// One concrete occurrence of an event in a date range (recurring events are expanded into several),
/// used by the month/week/day views and the dashboard.
/// </summary>
public class EventOccurrenceViewModel
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Location { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public bool IsAllDay { get; set; }
    public bool IsRecurring { get; set; }

    public int CalendarId { get; set; }
    public string CalendarName { get; set; } = string.Empty;
    public string CalendarColor { get; set; } = string.Empty;

    public string? CategoryName { get; set; }
    public string? CategoryColor { get; set; }
    public string? CategoryIcon { get; set; }
}
