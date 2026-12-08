namespace CalendarApp.Application.ViewModels;

using CalendarApp.Domain.Enums;

/// <summary>An invitation of a user to an event.</summary>
public class InvitationViewModel
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public DateTime EventStart { get; set; }
    public DateTime EventEnd { get; set; }
    public string? EventLocation { get; set; }

    public string InvitedUserId { get; set; } = string.Empty;
    public string InvitedUserName { get; set; } = string.Empty;
    public string InvitedUserEmail { get; set; } = string.Empty;
    public string InvitedByUserId { get; set; } = string.Empty;
    public string InvitedByName { get; set; } = string.Empty;

    public InvitationStatus Status { get; set; }
    public string? Message { get; set; }
    public DateTime SentAt { get; set; }
    public DateTime? RespondedAt { get; set; }

    public bool IsPending => Status == InvitationStatus.Pending;
}
