namespace CalendarApp.Application.DTOs;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Domain.Enums;

/// <summary>Body of <c>POST /api/calendars/{id}/shares</c>.</summary>
public class ShareCalendarRequestDto
{
    [Required(ErrorMessage = "The e-mail is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
    public string Email { get; set; } = string.Empty;

    [EnumDataType(typeof(ShareAccessLevel), ErrorMessage = "Invalid access level.")]
    public ShareAccessLevel AccessLevel { get; set; } = ShareAccessLevel.ReadOnly;
}

/// <summary>Body of <c>PUT /api/shares/{id}</c>.</summary>
public class UpdateShareRequestDto
{
    [EnumDataType(typeof(ShareAccessLevel), ErrorMessage = "Invalid access level.")]
    public ShareAccessLevel AccessLevel { get; set; }
}

/// <summary>Body of <c>POST /api/events/{id}/invitations</c>.</summary>
public class InviteUserRequestDto
{
    [Required(ErrorMessage = "The e-mail is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
    public string Email { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "The message can have at most {1} characters.")]
    public string? Message { get; set; }
}

/// <summary>Body of <c>PUT /api/invitations/{id}/respond</c>: <c>Accepted</c> or <c>Declined</c>.</summary>
public class RespondInvitationRequestDto
{
    [EnumDataType(typeof(InvitationStatus), ErrorMessage = "Invalid response.")]
    public InvitationStatus Response { get; set; }
}
