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

    [Required(ErrorMessage = "E-mail je povinný.")]
    [EmailAddress(ErrorMessage = "Zadajte platnú e-mailovú adresu.")]
    [Display(Name = "E-mail používateľa")]
    public string Email { get; set; } = string.Empty;

    [EnumDataType(typeof(ShareAccessLevel), ErrorMessage = "Neplatná úroveň prístupu.")]
    [Display(Name = "Úroveň prístupu")]
    public ShareAccessLevel AccessLevel { get; set; } = ShareAccessLevel.ReadOnly;
}
