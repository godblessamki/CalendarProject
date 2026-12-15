namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Application.DTOs;
using CalendarApp.Domain.Enums;

/// <summary>Admin create/edit form of an invitation. Event and invitee can only be chosen when creating. <see cref="Id"/> is 0 when creating.</summary>
public class AdminInvitationFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select an event.")]
    [Display(Name = "Event")]
    public int EventId { get; set; }

    [Required(ErrorMessage = "The invitee's e-mail is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
    [Display(Name = "Invitee's e-mail")]
    public string UserEmail { get; set; } = string.Empty;

    [EnumDataType(typeof(InvitationStatus), ErrorMessage = "Invalid invitation status.")]
    [Display(Name = "Status")]
    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;

    [StringLength(500, ErrorMessage = "The message can have at most {1} characters.")]
    [Display(Name = "Message")]
    public string? Message { get; set; }

    /// <summary>Title of the event (shown when editing, where it can't be changed).</summary>
    public string EventTitle { get; set; } = string.Empty;

    /// <summary>Events to choose from when creating; filled by the service.</summary>
    public IReadOnlyList<LookupItemDto> AvailableEvents { get; set; } = [];
}
