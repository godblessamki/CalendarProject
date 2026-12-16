namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.ViewModels;

/// <summary>Management of the calendar shares of all users in the Admin Area. No ownership checks: access is decided by role authorization.</summary>
public interface IAdminShareService : IAdminCrudService<AdminShareFormViewModel, AdminShareViewModel>
{
    /// <summary>A page of shares; search in the calendar name, filter by calendar, recipient (<see cref="AdminListQuery.UserId"/>) and accepted state.</summary>
    Task<PagedViewModel<AdminShareViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default);

    /// <summary>Calendars for the filter and for the create form.</summary>
    Task<IReadOnlyList<LookupItemDto>> GetCalendarOptionsAsync(CancellationToken cancellationToken = default);
}
