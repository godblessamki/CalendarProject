namespace CalendarApp.Application.ViewModels;

using CalendarApp.Domain.Enums;

/// <summary>An event invitation of any user (Admin Area list and detail).</summary>
public class AdminInvitationViewModel
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public DateTime EventStart { get; set; }
    public string InvitedUserId { get; set; } = string.Empty;
    public string InvitedUserName { get; set; } = string.Empty;
    public string InvitedUserEmail { get; set; } = string.Empty;
    public string InvitedByName { get; set; } = string.Empty;
    public InvitationStatus Status { get; set; }
    public DateTime SentAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public string? Message { get; set; }
}
