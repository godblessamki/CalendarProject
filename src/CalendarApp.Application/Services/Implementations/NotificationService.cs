namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.Common;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Interfaces;

/// <summary>
/// Reads and updates the user's notifications. Reminders (<see cref="Notification.RemindAt"/> in the future)
/// stay hidden until their time comes.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public NotificationService(IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<NotificationViewModel>> GetForUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var notifications = await _unitOfWork.Notifications.GetNotificationsByUserIdAsync(userId, cancellationToken);
        return Visible(notifications).Select(n => n.ToViewModel()).ToList();
    }

    public async Task<IReadOnlyList<NotificationViewModel>> GetRecentAsync(string userId, int count = 5, CancellationToken cancellationToken = default)
    {
        var notifications = await _unitOfWork.Notifications.GetNotificationsByUserIdAsync(userId, cancellationToken);
        return Visible(notifications).Take(count).Select(n => n.ToViewModel()).ToList();
    }

    public async Task<ServiceResult<NotificationViewModel>> GetByIdAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var (notification, failure) = await GetOwnAsync(id, userId, cancellationToken);
        if (notification is null)
        {
            return ServiceResult<NotificationViewModel>.From(failure!);
        }

        return Visible([notification]).Any()
            ? ServiceResult<NotificationViewModel>.Success(notification.ToViewModel())
            : ServiceResult<NotificationViewModel>.NotFound("The notification was not found.");
    }

    public async Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default)
    {
        var unread = await _unitOfWork.Notifications.GetUnreadByUserIdAsync(userId, cancellationToken);
        return Visible(unread).Count();
    }

    public async Task<ServiceResult> MarkAsReadAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var (notification, failure) = await GetOwnAsync(id, userId, cancellationToken);
        if (notification is null)
        {
            return failure!;
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = _timeProvider.GetUtcNow().UtcDateTime;
            _unitOfWork.Notifications.Update(notification);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return ServiceResult.Success();
    }

    public async Task MarkAllAsReadAsync(string userId, CancellationToken cancellationToken = default)
    {
        await _unitOfWork.Notifications.MarkAllAsReadAsync(userId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<ServiceResult> DeleteAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var (notification, failure) = await GetOwnAsync(id, userId, cancellationToken);
        if (notification is null)
        {
            return failure!;
        }

        _unitOfWork.Notifications.Delete(notification);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private IEnumerable<Notification> Visible(IEnumerable<Notification> notifications)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        return notifications.Where(n => n.RemindAt is null || n.RemindAt <= now);
    }

    private async Task<(Notification? Notification, ServiceResult? Failure)> GetOwnAsync(int id, string userId, CancellationToken cancellationToken)
    {
        var notification = await _unitOfWork.Notifications.GetByIdAsync(id, cancellationToken);
        if (notification is null)
        {
            return (null, ServiceResult.NotFound("The notification was not found."));
        }

        return notification.UserId == userId ? (notification, null) : (null, ServiceResult.Forbidden());
    }
}
