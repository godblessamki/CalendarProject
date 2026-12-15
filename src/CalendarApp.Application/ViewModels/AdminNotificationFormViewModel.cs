namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Domain.Enums;

/// <summary>Admin create/edit form of a notification. The recipient can only be chosen when creating. <see cref="Id"/> is 0 when creating.</summary>
public class AdminNotificationFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The recipient's e-mail is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid e-mail address.")]
    [Display(Name = "Recipient's e-mail")]
    public string UserEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "The message is required.")]
    [StringLength(500, ErrorMessage = "The message can have at most {1} characters.")]
    [Display(Name = "Message")]
    public string Message { get; set; } = string.Empty;

    [EnumDataType(typeof(NotificationType), ErrorMessage = "Invalid notification type.")]
    [Display(Name = "Type")]
    public NotificationType Type { get; set; } = NotificationType.System;

    [Display(Name = "Read")]
    public bool IsRead { get; set; }
}
