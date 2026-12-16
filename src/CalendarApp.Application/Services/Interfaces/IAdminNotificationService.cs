namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;

/// <summary>Management of the notifications of all users in the Admin Area (reminders not yet due included).</summary>
public interface IAdminNotificationService : IAdminCrudService<AdminNotificationFormViewModel, AdminNotificationViewModel>
{
    /// <summary>A page of notifications; search in the message, filter by recipient, type and read state.</summary>
    Task<PagedViewModel<AdminNotificationViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default);
}
