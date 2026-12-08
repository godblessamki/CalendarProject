namespace CalendarApp.Application.ViewModels;

/// <summary>Aggregated data for the signed-in user's dashboard.</summary>
public class DashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public int OwnedCalendarCount { get; set; }
    public int SharedCalendarCount { get; set; }
    public int UnreadNotificationCount { get; set; }

    public IReadOnlyList<EventOccurrenceViewModel> UpcomingEvents { get; set; } = [];
    public IReadOnlyList<InvitationViewModel> PendingInvitations { get; set; } = [];
    public IReadOnlyList<CalendarShareViewModel> PendingShares { get; set; } = [];
    public IReadOnlyList<NotificationViewModel> RecentNotifications { get; set; } = [];
}
