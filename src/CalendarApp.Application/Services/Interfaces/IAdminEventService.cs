namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.ViewModels;

/// <summary>Management of all events in the Admin Area. No ownership checks: who may call it is decided by role authorization.</summary>
public interface IAdminEventService
{
    /// <summary>A page of events; search in title and location, filter by calendar and category.</summary>
    Task<PagedViewModel<EventViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default);

    /// <summary>All calendars and categories for the filter dropdowns of the list.</summary>
    Task<AdminEventFilterOptionsDto> GetFilterOptionsAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<EventViewModel>> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>A create form with the dropdowns of all calendars and categories.</summary>
    Task<EventCreateViewModel> GetCreateModelAsync(int? calendarId = null, CancellationToken cancellationToken = default);

    Task<ServiceResult<EventEditViewModel>> GetForEditAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Fills the dropdowns again, e.g. after a failed POST.</summary>
    Task PopulateLookupsAsync(EventCreateViewModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(EventCreateViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Updates the event. Reminders of users are not touched.</summary>
    Task<ServiceResult> UpdateAsync(EventEditViewModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
