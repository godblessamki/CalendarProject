namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>Form for inviting a user to an event by e-mail.</summary>
public class InviteUserViewModel
{
    [Range(1, int.MaxValue)]
    public int EventId { get; set; }

    /// <summary>For display only.</summary>
    public string EventTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "The e-mail is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
    [Display(Name = "User's e-mail")]
    public string Email { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "The message can have at most {1} characters.")]
    [Display(Name = "Message")]
    public string? Message { get; set; }
}
