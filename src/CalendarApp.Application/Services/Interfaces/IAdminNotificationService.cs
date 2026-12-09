namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;

/// <summary>Management of the notifications of all users in the Admin Area (reminders not yet due included).</summary>
public interface IAdminNotificationService
{
    /// <summary>A page of notifications; search in the message, filter by recipient, type and read state.</summary>
    Task<PagedViewModel<AdminNotificationViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminNotificationViewModel>> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminNotificationFormViewModel>> GetForEditAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Creates a notification for the user with <see cref="AdminNotificationFormViewModel.UserEmail"/>.</summary>
    Task<ServiceResult<int>> CreateAsync(AdminNotificationFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Updates message, type and read state; the recipient does not change.</summary>
    Task<ServiceResult> UpdateAsync(AdminNotificationFormViewModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
