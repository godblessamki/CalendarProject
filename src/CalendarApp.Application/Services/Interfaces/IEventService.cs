namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;

/// <summary>Events in the user's calendars. Reading needs Read access (or an invitation), changes need Write access.</summary>
public interface IEventService
{
    Task<ServiceResult<EventViewModel>> GetDetailAsync(int id, string userId, CancellationToken cancellationToken = default);

    /// <summary>A pre-filled create form (dropdown options, default times, optional preselected calendar/start).</summary>
    Task<EventCreateViewModel> GetCreateModelAsync(string userId, int? calendarId = null, DateTime? start = null, CancellationToken cancellationToken = default);

    Task<ServiceResult<EventEditViewModel>> GetForEditAsync(int id, string userId, CancellationToken cancellationToken = default);

    /// <summary>Fills the dropdown options of a form again, e.g. after a failed POST.</summary>
    Task PopulateLookupsAsync(EventCreateViewModel model, string userId, CancellationToken cancellationToken = default);

    /// <summary>Creates the event and returns its id.</summary>
    Task<ServiceResult<int>> CreateAsync(EventCreateViewModel model, string userId, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(EventEditViewModel model, string userId, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Occurrences overlapping [<paramref name="from"/>, <paramref name="to"/>] in all calendars the user can read
    /// (optionally only in <paramref name="calendarIds"/>), with recurring events expanded.
    /// </summary>
    Task<IReadOnlyList<EventOccurrenceViewModel>> GetOccurrencesAsync(string userId, DateTime from, DateTime to, IReadOnlyCollection<int>? calendarIds = null, CancellationToken cancellationToken = default);

    /// <summary>The next occurrences from now on, within <paramref name="days"/> days, at most <paramref name="max"/>.</summary>
    Task<IReadOnlyList<EventOccurrenceViewModel>> GetUpcomingAsync(string userId, int days = 7, int max = 10, CancellationToken cancellationToken = default);
}
