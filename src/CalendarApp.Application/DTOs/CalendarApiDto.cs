namespace CalendarApp.Application.DTOs;

using System.ComponentModel.DataAnnotations;

/// <summary>A calendar in the Web API: request body of create/update and response. Read-only fields are ignored in requests.</summary>
public class CalendarApiDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Názov je povinný.")]
    [StringLength(100, ErrorMessage = "Názov môže mať maximálne {1} znakov.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Popis môže mať maximálne {1} znakov.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Farba je povinná.")]
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Farba musí byť v tvare #RRGGBB.")]
    public string Color { get; set; } = "#3a86ff";

    /// <summary>Read-only: the owner's user id and name.</summary>
    public string? OwnerId { get; set; }
    public string? OwnerName { get; set; }

    /// <summary>Read-only: what the current user may do (<c>Read</c>, <c>Write</c>, <c>Manage</c>, <c>Owner</c>).</summary>
    public string? Access { get; set; }
}
