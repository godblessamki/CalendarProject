namespace CalendarApp.Application.ViewModels;

using CalendarApp.Domain.Enums;

/// <summary>An in-app notification (navbar bell dropdown and the notifications page).</summary>
public class NotificationViewModel
{
    public int Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? RemindAt { get; set; }
    public int? EventId { get; set; }
}
