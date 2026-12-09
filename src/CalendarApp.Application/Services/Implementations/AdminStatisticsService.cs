namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Enums;
using CalendarApp.Domain.Interfaces;

public class AdminStatisticsService : IAdminStatisticsService
{
    private const int LatestEventCount = 5;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;
    private readonly TimeProvider _timeProvider;

    public AdminStatisticsService(IUnitOfWork unitOfWork, IUserService userService, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _userService = userService;
        _timeProvider = timeProvider;
    }

    public async Task<AdminDashboardViewModel> GetAsync(CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        var weekAhead = now.AddDays(7);

        var latest = await _unitOfWork.Events.GetPagedAsync(
            null,
            q => q.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id),
            1,
            LatestEventCount,
            [e => e.Calendar, e => e.Category!],
            cancellationToken);

        // The calls run one after another: they share one DbContext.
        return new AdminDashboardViewModel
        {
            UserCount = await _userService.CountUsersAsync(cancellationToken),
            CalendarCount = await _unitOfWork.Calendars.CountAsync(null, cancellationToken),
            EventCount = await _unitOfWork.Events.CountAsync(null, cancellationToken),
            CategoryCount = await _unitOfWork.Categories.CountAsync(null, cancellationToken),
            ShareCount = await _unitOfWork.CalendarShares.CountAsync(null, cancellationToken),
            PendingInvitationCount = await _unitOfWork.Invitations.CountAsync(i => i.Status == InvitationStatus.Pending, cancellationToken),
            UnreadNotificationCount = await _unitOfWork.Notifications.CountAsync(n => !n.IsRead, cancellationToken),
            EventsNext7Days = await _unitOfWork.Events.CountAsync(e => e.StartDate >= now && e.StartDate <= weekAhead, cancellationToken),
            LatestEvents = latest.Items.Select(e => e.ToViewModel(e.Calendar, e.Category, canEdit: true)).ToList()
        };
    }
}
