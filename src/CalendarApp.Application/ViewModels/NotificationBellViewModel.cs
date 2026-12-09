namespace CalendarApp.Application.ViewModels;

/// <summary>Data of the navbar bell: the unread count and the newest notifications.</summary>
public class NotificationBellViewModel
{
    public int UnreadCount { get; set; }
    public IReadOnlyList<NotificationViewModel> Recent { get; set; } = [];
}
