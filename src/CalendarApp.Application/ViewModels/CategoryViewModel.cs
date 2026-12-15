namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>Category form and list row. <see cref="Id"/> is 0 when creating.</summary>
public class CategoryViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The name is required.")]
    [StringLength(50, ErrorMessage = "The name can have at most {1} characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "The color is required.")]
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "The color must be in the #RRGGBB format.")]
    [Display(Name = "Color")]
    public string Color { get; set; } = "#ff2e88";

    [StringLength(50, ErrorMessage = "The icon can have at most {1} characters.")]
    [RegularExpression("^bi-[a-z0-9-]+$", ErrorMessage = "The icon must be a Bootstrap Icons class, e.g. bi-calendar-event.")]
    [Display(Name = "Icon")]
    public string? Icon { get; set; }
}
