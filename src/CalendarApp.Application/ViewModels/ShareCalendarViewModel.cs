namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Domain.Enums;

/// <summary>Form for sharing a calendar with another user by e-mail.</summary>
public class ShareCalendarViewModel
{
    [Range(1, int.MaxValue)]
    public int CalendarId { get; set; }

    /// <summary>For display only.</summary>
    public string CalendarName { get; set; } = string.Empty;

    /// <summary>For display only: whether the user may grant the Manage level (calendar owner).</summary>
    public bool CanGrantManage { get; set; }

    [Required(ErrorMessage = "The e-mail is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
    [Display(Name = "User's e-mail")]
    public string Email { get; set; } = string.Empty;

    [EnumDataType(typeof(ShareAccessLevel), ErrorMessage = "Invalid access level.")]
    [Display(Name = "Access level")]
    public ShareAccessLevel AccessLevel { get; set; } = ShareAccessLevel.ReadOnly;
}
