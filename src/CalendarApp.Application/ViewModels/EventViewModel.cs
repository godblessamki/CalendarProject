namespace CalendarApp.Application.ViewModels;

using CalendarApp.Domain.Enums;

/// <summary>Event detail (or a list row) with calendar, category and invitations.</summary>
public class EventViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsAllDay { get; set; }
    public RecurrenceType Recurrence { get; set; }
    public DateTime? RecurrenceEndDate { get; set; }

    public int CalendarId { get; set; }
    public string CalendarName { get; set; } = string.Empty;
    public string CalendarColor { get; set; } = string.Empty;

    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? CategoryColor { get; set; }
    public string? CategoryIcon { get; set; }

    /// <summary>True when the current user may edit or delete the event and invite users to it.</summary>
    public bool CanEdit { get; set; }

    public IReadOnlyList<InvitationViewModel> Invitations { get; set; } = [];

    public bool IsRecurring => Recurrence != RecurrenceType.None;
}
