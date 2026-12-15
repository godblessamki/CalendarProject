namespace CalendarApp.Application.DTOs;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Domain.Enums;

/// <summary>Body of <c>POST /api/calendars/{id}/shares</c>.</summary>
public class ShareCalendarRequestDto
{
    [Required(ErrorMessage = "E-mail je povinný.")]
    [EmailAddress(ErrorMessage = "Zadajte platnú e-mailovú adresu.")]
    public string Email { get; set; } = string.Empty;

    [EnumDataType(typeof(ShareAccessLevel), ErrorMessage = "Neplatná úroveň prístupu.")]
    public ShareAccessLevel AccessLevel { get; set; } = ShareAccessLevel.ReadOnly;
}

/// <summary>Body of <c>PUT /api/shares/{id}</c>.</summary>
public class UpdateShareRequestDto
{
    [EnumDataType(typeof(ShareAccessLevel), ErrorMessage = "Neplatná úroveň prístupu.")]
    public ShareAccessLevel AccessLevel { get; set; }
}

/// <summary>Body of <c>POST /api/events/{id}/invitations</c>.</summary>
public class InviteUserRequestDto
{
    [Required(ErrorMessage = "E-mail je povinný.")]
    [EmailAddress(ErrorMessage = "Zadajte platnú e-mailovú adresu.")]
    public string Email { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Správa môže mať maximálne {1} znakov.")]
    public string? Message { get; set; }
}

/// <summary>Body of <c>PUT /api/invitations/{id}/respond</c>: <c>Accepted</c> or <c>Declined</c>.</summary>
public class RespondInvitationRequestDto
{
    [EnumDataType(typeof(InvitationStatus), ErrorMessage = "Neplatná odpoveď.")]
    public InvitationStatus Response { get; set; }
}
