namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Domain.Enums;

/// <summary>Admin create/edit form of a notification. The recipient can only be chosen when creating. <see cref="Id"/> is 0 when creating.</summary>
public class AdminNotificationFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "E-mail príjemcu je povinný.")]
    [EmailAddress(ErrorMessage = "Zadajte platnú e-mailovú adresu.")]
    [Display(Name = "E-mail príjemcu")]
    public string UserEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Správa je povinná.")]
    [StringLength(500, ErrorMessage = "Správa môže mať maximálne {1} znakov.")]
    [Display(Name = "Správa")]
    public string Message { get; set; } = string.Empty;

    [EnumDataType(typeof(NotificationType), ErrorMessage = "Neplatný typ notifikácie.")]
    [Display(Name = "Typ")]
    public NotificationType Type { get; set; } = NotificationType.System;

    [Display(Name = "Prečítaná")]
    public bool IsRead { get; set; }
}
