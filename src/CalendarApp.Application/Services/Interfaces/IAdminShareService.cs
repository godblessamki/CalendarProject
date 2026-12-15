namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.ViewModels;

/// <summary>Management of the calendar shares of all users in the Admin Area. No ownership checks: access is decided by role authorization.</summary>
public interface IAdminShareService
{
    /// <summary>A page of shares; search in the calendar name, filter by calendar, recipient (<see cref="AdminListQuery.UserId"/>) and accepted state.</summary>
    Task<PagedViewModel<AdminShareViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default);

    /// <summary>Calendars for the filter and for the create form.</summary>
    Task<IReadOnlyList<LookupItemDto>> GetCalendarOptionsAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminShareViewModel>> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminShareFormViewModel>> GetForEditAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Shares the calendar with the user and notifies them (unless the share is created already accepted).</summary>
    Task<ServiceResult<int>> CreateAsync(AdminShareFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Updates access level and accepted state; calendar and recipient do not change.</summary>
    Task<ServiceResult> UpdateAsync(AdminShareFormViewModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
