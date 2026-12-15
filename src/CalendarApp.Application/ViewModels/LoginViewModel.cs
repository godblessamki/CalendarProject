namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

public class LoginViewModel
{
  [Required(ErrorMessage = "The e-mail is required.")]
  [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
  [Display(Name = "E-mail")]
  public string Email { get; set; } = string.Empty;

  [Required(ErrorMessage = "The password is required.")]
  [DataType(DataType.Password)]
  [Display(Name = "Password")]
  public string Password { get; set; } = string.Empty;

  [Display(Name = "Remember me")]
  public bool RememberMe { get; set; }

  public string? ReturnUrl { get; set; }
}