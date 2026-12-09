namespace CalendarApp.Application.ViewModels;

/// <summary>The calendar list page: the user's calendars and shares waiting for their answer.</summary>
public class CalendarIndexViewModel
{
    public IReadOnlyList<CalendarListItemViewModel> Calendars { get; set; } = [];

    /// <summary>Calendars shared with the user that they have not accepted yet.</summary>
    public IReadOnlyList<CalendarShareViewModel> PendingShares { get; set; } = [];
}
