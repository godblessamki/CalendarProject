namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;

/// <summary>Create/edit form of a calendar. <see cref="Id"/> is 0 when creating.</summary>
public class CalendarFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Názov je povinný.")]
    [StringLength(100, ErrorMessage = "Názov môže mať maximálne {1} znakov.")]
    [Display(Name = "Názov")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Popis môže mať maximálne {1} znakov.")]
    [Display(Name = "Popis")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Farba je povinná.")]
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Farba musí byť v tvare #RRGGBB.")]
    [Display(Name = "Farba")]
    public string Color { get; set; } = "#3a86ff";
}
