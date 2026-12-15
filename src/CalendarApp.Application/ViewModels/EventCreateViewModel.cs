namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.Validation;
using CalendarApp.Domain.Enums;

/// <summary>Form for creating an event; base of <see cref="EventEditViewModel"/>.</summary>
public class EventCreateViewModel
{
    [Required(ErrorMessage = "The title is required.")]
    [StringLength(200, ErrorMessage = "The title can have at most {1} characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "The description can have at most {1} characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [StringLength(255, ErrorMessage = "The location can have at most {1} characters.")]
    [Display(Name = "Location")]
    public string? Location { get; set; }

    [Required(ErrorMessage = "The start is required.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Start")]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "The end is required.")]
    [DataType(DataType.DateTime)]
    [DateAfter(nameof(StartDate))]
    [Display(Name = "End")]
    public DateTime EndDate { get; set; }

    [Display(Name = "All-day event")]
    public bool IsAllDay { get; set; }

    [EnumDataType(typeof(RecurrenceType), ErrorMessage = "Invalid recurrence type.")]
    [Display(Name = "Repeat")]
    public RecurrenceType Recurrence { get; set; } = RecurrenceType.None;

    [DataType(DataType.Date)]
    [DateAfter(nameof(StartDate), ErrorMessage = "The recurrence end must be after the start of the event.")]
    [Display(Name = "Repeat until")]
    public DateTime? RecurrenceEndDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a calendar.")]
    [Display(Name = "Calendar")]
    public int CalendarId { get; set; }

    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    /// <summary>
    /// Minutes before the start at which the user wants a reminder notification; null = no reminder.
    /// For a recurring event only the first occurrence is reminded.
    /// </summary>
    [Range(0, 10080, ErrorMessage = "The reminder can be set at most a week ahead.")]
    [Display(Name = "Remind me")]
    public int? ReminderMinutes { get; set; }

    /// <summary>Calendars the user may add events to (dropdown options; not posted back).</summary>
    public IReadOnlyList<LookupItemDto> AvailableCalendars { get; set; } = [];

    /// <summary>Categories (dropdown options; not posted back).</summary>
    public IReadOnlyList<LookupItemDto> AvailableCategories { get; set; } = [];
}
