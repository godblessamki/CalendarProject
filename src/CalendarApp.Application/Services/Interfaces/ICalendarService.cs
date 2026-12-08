namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.ViewModels;

/// <summary>Calendars of a user: owned ones and accepted shares. Every method checks the user's access.</summary>
public interface ICalendarService
{
    /// <summary>Owned calendars followed by calendars shared with the user (accepted shares only).</summary>
    Task<IReadOnlyList<CalendarListItemViewModel>> GetCalendarsForUserAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Calendars the user may add events to (owned, Manage or ReadWrite share), for dropdowns.</summary>
    Task<IReadOnlyList<LookupItemDto>> GetWritableCalendarsAsync(string userId, CancellationToken cancellationToken = default);

    Task<ServiceResult<CalendarDetailViewModel>> GetDetailAsync(int id, string userId, CancellationToken cancellationToken = default);

    /// <summary>Edit form data; requires Manage access.</summary>
    Task<ServiceResult<CalendarFormViewModel>> GetForEditAsync(int id, string userId, CancellationToken cancellationToken = default);

    /// <summary>Creates a calendar owned by the user and returns its id.</summary>
    Task<ServiceResult<int>> CreateAsync(CalendarFormViewModel model, string userId, CancellationToken cancellationToken = default);

    /// <summary>Updates name, description and color; requires Manage access.</summary>
    Task<ServiceResult> UpdateAsync(CalendarFormViewModel model, string userId, CancellationToken cancellationToken = default);

    /// <summary>Deletes the calendar with its events and shares; owner only.</summary>
    Task<ServiceResult> DeleteAsync(int id, string userId, CancellationToken cancellationToken = default);
}
