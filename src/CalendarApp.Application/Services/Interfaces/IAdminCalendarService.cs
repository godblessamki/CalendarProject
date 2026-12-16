namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;

/// <summary>Management of all calendars in the Admin Area. No ownership checks: who may call it is decided by role authorization.</summary>
public interface IAdminCalendarService : IAdminCrudService<AdminCalendarFormViewModel, CalendarDetailViewModel>
{
    /// <summary>A page of calendars; search in name and description, filter by owner (<see cref="AdminListQuery.UserId"/>).</summary>
    Task<PagedViewModel<AdminCalendarListItemViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default);
}
