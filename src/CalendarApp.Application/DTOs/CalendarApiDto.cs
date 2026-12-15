namespace CalendarApp.Application.DTOs;

using System.ComponentModel.DataAnnotations;

/// <summary>A calendar in the Web API: request body of create/update and response. Read-only fields are ignored in requests.</summary>
public class CalendarApiDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The name is required.")]
    [StringLength(100, ErrorMessage = "The name can have at most {1} characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "The description can have at most {1} characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "The color is required.")]
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "The color must be in the #RRGGBB format.")]
    public string Color { get; set; } = "#3a86ff";

    /// <summary>Read-only: the owner's user id and name.</summary>
    public string? OwnerId { get; set; }
    public string? OwnerName { get; set; }

    /// <summary>Read-only: what the current user may do (<c>Read</c>, <c>Write</c>, <c>Manage</c>, <c>Owner</c>).</summary>
    public string? Access { get; set; }
}
