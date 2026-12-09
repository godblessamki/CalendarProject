namespace CalendarApp.Application.ViewModels;

using CalendarApp.Domain.Enums;

/// <summary>A notification of any user (Admin Area list and detail).</summary>
public class AdminNotificationViewModel
{
    public int Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? RemindAt { get; set; }
    public int? EventId { get; set; }
    public string? EventTitle { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
}
