namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Application.DTOs;
using CalendarApp.Domain.Enums;

/// <summary>Admin create/edit form of a calendar share. Calendar and recipient can only be chosen when creating. <see cref="Id"/> is 0 when creating.</summary>
public class AdminShareFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vyberte kalendár.")]
    [Display(Name = "Kalendár")]
    public int CalendarId { get; set; }

    [Required(ErrorMessage = "E-mail príjemcu je povinný.")]
    [EmailAddress(ErrorMessage = "Zadajte platnú e-mailovú adresu.")]
    [Display(Name = "E-mail príjemcu")]
    public string UserEmail { get; set; } = string.Empty;

    [EnumDataType(typeof(ShareAccessLevel), ErrorMessage = "Neplatná úroveň prístupu.")]
    [Display(Name = "Úroveň prístupu")]
    public ShareAccessLevel AccessLevel { get; set; } = ShareAccessLevel.ReadOnly;

    [Display(Name = "Prijaté")]
    public bool IsAccepted { get; set; }

    /// <summary>Name of the calendar (shown when editing, where it can't be changed).</summary>
    public string CalendarName { get; set; } = string.Empty;

    /// <summary>Calendars to choose from when creating; filled by the service.</summary>
    public IReadOnlyList<LookupItemDto> AvailableCalendars { get; set; } = [];
}
