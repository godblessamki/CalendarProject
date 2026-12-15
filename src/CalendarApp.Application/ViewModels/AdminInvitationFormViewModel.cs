namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Application.DTOs;
using CalendarApp.Domain.Enums;

/// <summary>Admin create/edit form of an invitation. Event and invitee can only be chosen when creating. <see cref="Id"/> is 0 when creating.</summary>
public class AdminInvitationFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vyberte udalosť.")]
    [Display(Name = "Udalosť")]
    public int EventId { get; set; }

    [Required(ErrorMessage = "E-mail pozvaného je povinný.")]
    [EmailAddress(ErrorMessage = "Zadajte platnú e-mailovú adresu.")]
    [Display(Name = "E-mail pozvaného")]
    public string UserEmail { get; set; } = string.Empty;

    [EnumDataType(typeof(InvitationStatus), ErrorMessage = "Neplatný stav pozvánky.")]
    [Display(Name = "Stav")]
    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;

    [StringLength(500, ErrorMessage = "Správa môže mať maximálne {1} znakov.")]
    [Display(Name = "Správa")]
    public string? Message { get; set; }

    /// <summary>Title of the event (shown when editing, where it can't be changed).</summary>
    public string EventTitle { get; set; } = string.Empty;

    /// <summary>Events to choose from when creating; filled by the service.</summary>
    public IReadOnlyList<LookupItemDto> AvailableEvents { get; set; } = [];
}
