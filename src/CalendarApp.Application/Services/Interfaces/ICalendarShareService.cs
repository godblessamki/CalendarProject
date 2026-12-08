namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Enums;

/// <summary>Sharing calendars with other users. Sharing creates a CalendarShared notification for the recipient.</summary>
public interface ICalendarShareService
{
    /// <summary>All shares of a calendar; requires Manage access.</summary>
    Task<ServiceResult<IReadOnlyList<CalendarShareViewModel>>> GetSharesForCalendarAsync(int calendarId, string userId, CancellationToken cancellationToken = default);

    /// <summary>Shares offered to the user that they have not accepted yet.</summary>
    Task<IReadOnlyList<CalendarShareViewModel>> GetPendingSharesAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>An empty share form for the calendar; requires Manage access.</summary>
    Task<ServiceResult<ShareCalendarViewModel>> GetShareFormAsync(int calendarId, string userId, CancellationToken cancellationToken = default);

    /// <summary>Shares the calendar with the user with the given e-mail and returns the share id. Granting Manage requires ownership.</summary>
    Task<ServiceResult<int>> ShareAsync(ShareCalendarViewModel model, string userId, CancellationToken cancellationToken = default);

    /// <summary>The recipient accepts a pending share.</summary>
    Task<ServiceResult> AcceptAsync(int shareId, string userId, CancellationToken cancellationToken = default);

    /// <summary>The recipient declines a pending share (it is removed).</summary>
    Task<ServiceResult> DeclineAsync(int shareId, string userId, CancellationToken cancellationToken = default);

    /// <summary>Changes the access level; requires Manage access (Manage level only by the owner).</summary>
    Task<ServiceResult> UpdateAccessLevelAsync(int shareId, ShareAccessLevel accessLevel, string userId, CancellationToken cancellationToken = default);

    /// <summary>Removes a share: by a user with Manage access, or by the recipient leaving the calendar.</summary>
    Task<ServiceResult> RevokeAsync(int shareId, string userId, CancellationToken cancellationToken = default);
}
