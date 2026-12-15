namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>Create/edit form of a calendar. <see cref="Id"/> is 0 when creating.</summary>
public class CalendarFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The name is required.")]
    [StringLength(100, ErrorMessage = "The name can have at most {1} characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "The description can have at most {1} characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "The color is required.")]
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "The color must be in the #RRGGBB format.")]
    [Display(Name = "Color")]
    public string Color { get; set; } = "#3a86ff";
}
