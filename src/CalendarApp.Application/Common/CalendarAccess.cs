namespace CalendarApp.Application.Common;

/// <summary>
/// Effective access of a user to a calendar, ordered so that a higher value includes every lower right.
/// Derived from <c>Calendar.OwnerId</c> and an accepted <c>CalendarShare.AccessLevel</c>.
/// </summary>
public enum CalendarAccess
{
    /// <summary>No access.</summary>
    None = 0,

    /// <summary>View the calendar and its events (share level ReadOnly).</summary>
    Read = 1,

    /// <summary>Also create, edit and delete events and invite users (share level ReadWrite).</summary>
    Write = 2,

    /// <summary>Also edit the calendar and manage its shares (share level Manage).</summary>
    Manage = 3,

    /// <summary>The owner: everything, including deleting the calendar.</summary>
    Owner = 4
}
