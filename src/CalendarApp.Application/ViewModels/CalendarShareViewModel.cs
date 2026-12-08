namespace CalendarApp.Application.ViewModels;

using CalendarApp.Domain.Enums;

/// <summary>A share of a calendar with one user (for the owner's list and the recipient's pending list).</summary>
public class CalendarShareViewModel
{
    public int Id { get; set; }
    public int CalendarId { get; set; }
    public string CalendarName { get; set; } = string.Empty;
    public string CalendarColor { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string SharedWithUserId { get; set; } = string.Empty;
    public string SharedWithName { get; set; } = string.Empty;
    public string SharedWithEmail { get; set; } = string.Empty;
    public ShareAccessLevel AccessLevel { get; set; }
    public bool IsAccepted { get; set; }
    public DateTime SharedAt { get; set; }
}
