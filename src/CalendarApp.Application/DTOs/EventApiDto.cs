namespace CalendarApp.Application.DTOs;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Application.Validation;
using CalendarApp.Domain.Enums;

/// <summary>
/// An event in the Web API: request body of create/update and response. Dates are wall-clock (local) times
/// without a time zone; an all-day event starts at midnight of its first day and ends at midnight after its last day.
/// </summary>
public class EventApiDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The name is required.")]
    [StringLength(200, ErrorMessage = "The name can have at most {1} characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "The description can have at most {1} characters.")]
    public string? Description { get; set; }

    [StringLength(255, ErrorMessage = "The location can have at most {1} characters.")]
    public string? Location { get; set; }

    public DateTime StartDate { get; set; }

    [DateAfter(nameof(StartDate))]
    public DateTime EndDate { get; set; }

    public bool IsAllDay { get; set; }

    [EnumDataType(typeof(RecurrenceType), ErrorMessage = "Invalid recurrence type.")]
    public RecurrenceType Recurrence { get; set; } = RecurrenceType.None;

    [DateAfter(nameof(StartDate), ErrorMessage = "The recurrence end must be after the start of the event.")]
    public DateTime? RecurrenceEndDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a calendar.")]
    public int CalendarId { get; set; }

    public int? CategoryId { get; set; }

    /// <summary>Request only: minutes before the first occurrence to remind the current user (0–10080), or null for no reminder.</summary>
    [Range(0, 10080, ErrorMessage = "The reminder can be set at most a week ahead.")]
    public int? ReminderMinutes { get; set; }

    /// <summary>Read-only fields of the response.</summary>
    public string? CalendarName { get; set; }
    public string? CategoryName { get; set; }
    public bool CanEdit { get; set; }
}
