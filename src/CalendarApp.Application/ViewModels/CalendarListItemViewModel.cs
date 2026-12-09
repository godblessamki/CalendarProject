namespace CalendarApp.Application.ViewModels;

using CalendarApp.Application.Common;

/// <summary>A calendar in the user's list (owned or shared with them).</summary>
public class CalendarListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Color { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public CalendarAccess Access { get; set; }

    /// <summary>Id of the user's share of this calendar; null for calendars they own.</summary>
    public int? ShareId { get; set; }

    public bool IsOwner => Access == CalendarAccess.Owner;
    public bool CanEditEvents => Access >= CalendarAccess.Write;
}
