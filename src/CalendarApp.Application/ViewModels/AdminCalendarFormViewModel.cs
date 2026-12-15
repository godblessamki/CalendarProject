namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>Admin create/edit form of a calendar: unlike the user form it can set (or change) the owner. <see cref="Id"/> is 0 when creating.</summary>
public class AdminCalendarFormViewModel : CalendarFormViewModel
{
    [Required(ErrorMessage = "The owner's e-mail is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
    [Display(Name = "Owner's e-mail")]
    public string OwnerEmail { get; set; } = string.Empty;
}
