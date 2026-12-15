namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Admin create/edit form of a user. There is deliberately no password hash and no way to change an existing
/// password: <see cref="Password"/> is only used for the initial password when creating. <see cref="Id"/> is empty when creating.
/// </summary>
public class AdminUserFormViewModel
{
    public string Id { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-mail je povinný.")]
    [EmailAddress(ErrorMessage = "Zadajte platnú e-mailovú adresu.")]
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

    [Display(Name = "Role")]
    public List<string> Roles { get; set; } = [];

    /// <summary>Initial password; required when creating, ignored when editing.</summary>
    [DataType(DataType.Password)]
    [Display(Name = "Počiatočné heslo")]
    public string? Password { get; set; }

    public bool IsNew => string.IsNullOrEmpty(Id);
}
