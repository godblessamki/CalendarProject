namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

public class RegisterViewModel
{
  [Required(ErrorMessage = "The first name is required.")]
  [StringLength(25, ErrorMessage = "The first name can have at most 25 characters.")]
  [Display(Name = "First name")]
  public string FirstName { get; set; } = string.Empty;

  [Required(ErrorMessage = "The last name is required.")]
  [StringLength(25, ErrorMessage = "The last name can have at most 25 characters.")]
  [Display(Name = "Last name")]
  public string LastName { get; set; } = string.Empty;

  [Required(ErrorMessage = "The e-mail is required.")]
  [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
  [Display(Name = "E-mail")]
  public string Email { get; set; } = string.Empty;

  [Required(ErrorMessage = "The password is required.")]
  [StringLength(50, MinimumLength = 8, ErrorMessage = "The password must be at least {2} characters long.")]
  [DataType(DataType.Password)]
  [Display(Name = "Password")]
  public string Password { get; set; } = string.Empty;

  [DataType(DataType.Password)]
  [Display(Name = "Confirm password")]
  [Compare("Password", ErrorMessage = "The passwords do not match.")]
  public string ConfirmPassword { get; set; } = string.Empty;
}