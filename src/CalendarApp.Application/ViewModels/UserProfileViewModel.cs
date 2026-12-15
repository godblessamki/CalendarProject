namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>The user's profile. Only the name fields are editable; the password is never part of it.</summary>
public class UserProfileViewModel
{
    public string Id { get; set; } = string.Empty;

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

    [Display(Name = "Profile picture")]
    public string? ProfileImagePath { get; set; }

    [Display(Name = "Registered")]
    public DateTime CreatedAt { get; set; }

    public IReadOnlyList<string> Roles { get; set; } = [];

    public string FullName => $"{FirstName} {LastName}".Trim();
}
