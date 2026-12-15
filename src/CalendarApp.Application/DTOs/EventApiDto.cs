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

    [Required(ErrorMessage = "Názov je povinný.")]
    [StringLength(200, ErrorMessage = "Názov môže mať maximálne {1} znakov.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Popis môže mať maximálne {1} znakov.")]
    public string? Description { get; set; }

    [StringLength(255, ErrorMessage = "Miesto môže mať maximálne {1} znakov.")]
    public string? Location { get; set; }

    public DateTime StartDate { get; set; }

    [DateAfter(nameof(StartDate))]
    public DateTime EndDate { get; set; }

    public bool IsAllDay { get; set; }

    [EnumDataType(typeof(RecurrenceType), ErrorMessage = "Neplatný typ opakovania.")]
    public RecurrenceType Recurrence { get; set; } = RecurrenceType.None;

    [DateAfter(nameof(StartDate), ErrorMessage = "Koniec opakovania musí byť neskôr ako začiatok udalosti.")]
    public DateTime? RecurrenceEndDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vyberte kalendár.")]
    public int CalendarId { get; set; }

    public int? CategoryId { get; set; }

    /// <summary>Request only: minutes before the first occurrence to remind the current user (0–10080), or null for no reminder.</summary>
    [Range(0, 10080, ErrorMessage = "Pripomienka môže byť najviac týždeň vopred.")]
    public int? ReminderMinutes { get; set; }

    /// <summary>Read-only fields of the response.</summary>
    public string? CalendarName { get; set; }
    public string? CategoryName { get; set; }
    public bool CanEdit { get; set; }
}
