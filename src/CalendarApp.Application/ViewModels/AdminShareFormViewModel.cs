namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Application.DTOs;
using CalendarApp.Domain.Enums;

/// <summary>Admin create/edit form of a calendar share. Calendar and recipient can only be chosen when creating. <see cref="Id"/> is 0 when creating.</summary>
public class AdminShareFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a calendar.")]
    [Display(Name = "Calendar")]
    public int CalendarId { get; set; }

    [Required(ErrorMessage = "The recipient's e-mail is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
    [Display(Name = "Recipient's e-mail")]
    public string UserEmail { get; set; } = string.Empty;

    [EnumDataType(typeof(ShareAccessLevel), ErrorMessage = "Invalid access level.")]
    [Display(Name = "Access level")]
    public ShareAccessLevel AccessLevel { get; set; } = ShareAccessLevel.ReadOnly;

    [Display(Name = "Accepted")]
    public bool IsAccepted { get; set; }

    /// <summary>Name of the calendar (shown when editing, where it can't be changed).</summary>
    public string CalendarName { get; set; } = string.Empty;

    /// <summary>Calendars to choose from when creating; filled by the service.</summary>
    public IReadOnlyList<LookupItemDto> AvailableCalendars { get; set; } = [];
}
