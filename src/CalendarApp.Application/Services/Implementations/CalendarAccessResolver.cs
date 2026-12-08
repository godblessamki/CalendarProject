namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.Common;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Domain.Interfaces;

/// <summary>
/// Resource-based authorization for calendars: computes a user's <see cref="CalendarAccess"/> from
/// ownership and accepted shares. Shared by all services that touch calendar data.
/// </summary>
internal static class CalendarAccessResolver
{
    public static async Task<CalendarAccess> GetAccessAsync(IUnitOfWork unitOfWork, Calendar calendar, string userId, CancellationToken cancellationToken)
    {
        if (calendar.OwnerId == userId)
        {
            return CalendarAccess.Owner;
        }

        var share = await unitOfWork.CalendarShares.GetShareAsync(calendar.Id, userId, cancellationToken);
        return FromShare(share);
    }

    public static CalendarAccess FromShare(CalendarShare? share)
    {
        if (share is null || !share.IsAccepted)
        {
            return CalendarAccess.None;
        }

        return share.AccessLevel switch
        {
            ShareAccessLevel.ReadOnly => CalendarAccess.Read,
            ShareAccessLevel.ReadWrite => CalendarAccess.Write,
            ShareAccessLevel.Manage => CalendarAccess.Manage,
            _ => CalendarAccess.None
        };
    }

    /// <summary>Owned calendars plus calendars from accepted shares, each with the user's access.</summary>
    public static async Task<IReadOnlyList<(Calendar Calendar, CalendarAccess Access)>> GetAccessibleCalendarsAsync(IUnitOfWork unitOfWork, string userId, CancellationToken cancellationToken)
    {
        var owned = await unitOfWork.Calendars.GetCalendarsByUserIdAsync(userId, cancellationToken);
        var shares = await unitOfWork.CalendarShares.GetSharesByUserIdAsync(userId, cancellationToken);

        var result = owned.Select(c => (c, CalendarAccess.Owner)).ToList();
        result.AddRange(shares
            .Where(s => s.IsAccepted && s.Calendar.OwnerId != userId)
            .OrderBy(s => s.Calendar.Name)
            .Select(s => (s.Calendar, FromShare(s))));
        return result;
    }
}
