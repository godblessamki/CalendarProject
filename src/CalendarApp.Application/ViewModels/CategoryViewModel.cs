namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>Category form and list row. <see cref="Id"/> is 0 when creating.</summary>
public class CategoryViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Názov je povinný.")]
    [StringLength(50, ErrorMessage = "Názov môže mať maximálne {1} znakov.")]
    [Display(Name = "Názov")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Farba je povinná.")]
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Farba musí byť v tvare #RRGGBB.")]
    [Display(Name = "Farba")]
    public string Color { get; set; } = "#ff2e88";

    [StringLength(50, ErrorMessage = "Ikona môže mať maximálne {1} znakov.")]
    [RegularExpression("^bi-[a-z0-9-]+$", ErrorMessage = "Ikona musí byť trieda Bootstrap Icons, napr. bi-calendar-event.")]
    [Display(Name = "Ikona")]
    public string? Icon { get; set; }
}
