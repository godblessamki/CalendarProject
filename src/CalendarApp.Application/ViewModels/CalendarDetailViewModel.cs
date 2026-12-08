namespace CalendarApp.Application.ViewModels;

using CalendarApp.Application.Common;

/// <summary>Calendar detail with its events and (for users who can manage it) its shares.</summary>
public class CalendarDetailViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Color { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public CalendarAccess Access { get; set; }

    public IReadOnlyList<EventViewModel> Events { get; set; } = [];

    /// <summary>Shares of the calendar; empty unless the user can manage the calendar.</summary>
    public IReadOnlyList<CalendarShareViewModel> Shares { get; set; } = [];

    public bool CanEditEvents => Access >= CalendarAccess.Write;
    public bool CanEdit => Access >= CalendarAccess.Manage;
    public bool CanManageShares => Access >= CalendarAccess.Manage;
    public bool CanDelete => Access == CalendarAccess.Owner;
}
