namespace CalendarApp.Application.ViewModels;

using CalendarApp.Domain.Enums;

/// <summary>Search, filters and page of an Admin Area list, bound from the query string. Unused filters stay null.</summary>
public class AdminListQuery
{
    public string? Search { get; set; }
    public int Page { get; set; } = 1;

    /// <summary>Owner of calendars (or recipient of notifications).</summary>
    public string? UserId { get; set; }
    public int? CalendarId { get; set; }
    public int? CategoryId { get; set; }
    public int? EventId { get; set; }
    public NotificationType? Type { get; set; }
    public bool? IsRead { get; set; }
    public bool? IsAccepted { get; set; }
    public InvitationStatus? Status { get; set; }
    public string? Role { get; set; }
}
