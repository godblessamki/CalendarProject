namespace CalendarApp.Application.ViewModels;

/// <summary>Statistics shown on the Admin Area dashboard.</summary>
public class AdminDashboardViewModel
{
    public int UserCount { get; set; }
    public int CalendarCount { get; set; }
    public int EventCount { get; set; }
    public int CategoryCount { get; set; }
    public int ShareCount { get; set; }
    public int PendingInvitationCount { get; set; }
    public int UnreadNotificationCount { get; set; }

    /// <summary>Events that start within the next 7 days (the first occurrence of recurring ones).</summary>
    public int EventsNext7Days { get; set; }

    public IReadOnlyList<EventViewModel> LatestEvents { get; set; } = [];
}
