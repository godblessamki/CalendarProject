namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;

/// <summary>Composes the dashboard from the other services (calls run one after another on the shared DbContext).</summary>
public class DashboardService : IDashboardService
{
    private readonly ICalendarService _calendarService;
    private readonly IEventService _eventService;
    private readonly IInvitationService _invitationService;
    private readonly ICalendarShareService _calendarShareService;
    private readonly INotificationService _notificationService;
    private readonly IUserService _userService;

    public DashboardService(
        ICalendarService calendarService,
        IEventService eventService,
        IInvitationService invitationService,
        ICalendarShareService calendarShareService,
        INotificationService notificationService,
        IUserService userService)
    {
        _calendarService = calendarService;
        _eventService = eventService;
        _invitationService = invitationService;
        _calendarShareService = calendarShareService;
        _notificationService = notificationService;
        _userService = userService;
    }

    public async Task<DashboardViewModel> GetDashboardAsync(string userId, CancellationToken cancellationToken = default)
    {
        var calendars = await _calendarService.GetCalendarsForUserAsync(userId, cancellationToken);
        var users = await _userService.GetUserSummariesAsync([userId], cancellationToken);

        return new DashboardViewModel
        {
            FullName = users.TryGetValue(userId, out var user) ? user.FullName : string.Empty,
            OwnedCalendarCount = calendars.Count(c => c.IsOwner),
            SharedCalendarCount = calendars.Count(c => !c.IsOwner),
            UpcomingEvents = await _eventService.GetUpcomingAsync(userId, cancellationToken: cancellationToken),
            PendingInvitations = await _invitationService.GetInvitationsForUserAsync(userId, pendingOnly: true, cancellationToken),
            PendingShares = await _calendarShareService.GetPendingSharesAsync(userId, cancellationToken),
            UnreadNotificationCount = await _notificationService.GetUnreadCountAsync(userId, cancellationToken),
            RecentNotifications = await _notificationService.GetRecentAsync(userId, cancellationToken: cancellationToken)
        };
    }
}
