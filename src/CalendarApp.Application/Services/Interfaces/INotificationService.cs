namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;

/// <summary>The user's in-app notifications. They are created by the services that trigger them.</summary>
public interface INotificationService
{
    Task<IReadOnlyList<NotificationViewModel>> GetForUserAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>The newest <paramref name="count"/> notifications (navbar dropdown).</summary>
    Task<IReadOnlyList<NotificationViewModel>> GetRecentAsync(string userId, int count = 5, CancellationToken cancellationToken = default);

    /// <summary>One of the user's own notifications (a reminder that is not due yet counts as not found).</summary>
    Task<ServiceResult<NotificationViewModel>> GetByIdAsync(int id, string userId, CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default);

    Task<ServiceResult> MarkAsReadAsync(int id, string userId, CancellationToken cancellationToken = default);

    Task MarkAllAsReadAsync(string userId, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, string userId, CancellationToken cancellationToken = default);
}
