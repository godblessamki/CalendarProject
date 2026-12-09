namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;

/// <summary>Management of all calendars in the Admin Area. No ownership checks: who may call it is decided by role authorization.</summary>
public interface IAdminCalendarService
{
    /// <summary>A page of calendars; search in name and description, filter by owner (<see cref="AdminListQuery.UserId"/>).</summary>
    Task<PagedViewModel<AdminCalendarListItemViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default);

    /// <summary>Calendar with all its events and shares.</summary>
    Task<ServiceResult<CalendarDetailViewModel>> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminCalendarFormViewModel>> GetForEditAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Creates a calendar owned by the user with <see cref="AdminCalendarFormViewModel.OwnerEmail"/>.</summary>
    Task<ServiceResult<int>> CreateAsync(AdminCalendarFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Updates the calendar; the owner is changed when the e-mail differs.</summary>
    Task<ServiceResult> UpdateAsync(AdminCalendarFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Deletes the calendar with its events and shares.</summary>
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
