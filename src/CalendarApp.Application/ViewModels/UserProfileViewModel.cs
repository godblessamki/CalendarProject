namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>The user's profile. Only the name fields are editable; the password is never part of it.</summary>
public class UserProfileViewModel
{
    public string Id { get; set; } = string.Empty;

    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Meno je povinné.")]
    [StringLength(100, ErrorMessage = "Meno môže mať maximálne {1} znakov.")]
    [Display(Name = "Meno")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Priezvisko je povinné.")]
    [StringLength(100, ErrorMessage = "Priezvisko môže mať maximálne {1} znakov.")]
    [Display(Name = "Priezvisko")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Profilový obrázok")]
    public string? ProfileImagePath { get; set; }

    [Display(Name = "Registrovaný")]
    public DateTime CreatedAt { get; set; }

    public IReadOnlyList<string> Roles { get; set; } = [];

    public string FullName => $"{FirstName} {LastName}".Trim();
}
