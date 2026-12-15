namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Admin create/edit form of a user. There is deliberately no password hash and no way to change an existing
/// password: <see cref="Password"/> is only used for the initial password when creating. <see cref="Id"/> is empty when creating.
/// </summary>
public class AdminUserFormViewModel
{
    public string Id { get; set; } = string.Empty;

    [Required(ErrorMessage = "The e-mail is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "The first name is required.")]
    [StringLength(100, ErrorMessage = "The first name can have at most {1} characters.")]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "The last name is required.")]
    [StringLength(100, ErrorMessage = "The last name can have at most {1} characters.")]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Role")]
    public List<string> Roles { get; set; } = [];

    /// <summary>Initial password; required when creating, ignored when editing.</summary>
    [DataType(DataType.Password)]
    [Display(Name = "Initial password")]
    public string? Password { get; set; }

    public bool IsNew => string.IsNullOrEmpty(Id);
}
