namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>Admin create/edit form of a calendar: unlike the user form it can set (or change) the owner. <see cref="Id"/> is 0 when creating.</summary>
public class AdminCalendarFormViewModel : CalendarFormViewModel
{
    [Required(ErrorMessage = "E-mail vlastníka je povinný.")]
    [EmailAddress(ErrorMessage = "Zadajte platnú e-mailovú adresu.")]
    [Display(Name = "E-mail vlastníka")]
    public string OwnerEmail { get; set; } = string.Empty;
}
