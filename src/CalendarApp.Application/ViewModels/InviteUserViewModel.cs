namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>Form for inviting a user to an event by e-mail.</summary>
public class InviteUserViewModel
{
    [Range(1, int.MaxValue)]
    public int EventId { get; set; }

    /// <summary>For display only.</summary>
    public string EventTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-mail je povinný.")]
    [EmailAddress(ErrorMessage = "Zadajte platnú e-mailovú adresu.")]
    [Display(Name = "E-mail používateľa")]
    public string Email { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Správa môže mať maximálne {1} znakov.")]
    [Display(Name = "Správa")]
    public string? Message { get; set; }
}
