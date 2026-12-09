namespace CalendarApp.Application.ViewModels;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.Validation;
using CalendarApp.Domain.Enums;

/// <summary>Form for creating an event; base of <see cref="EventEditViewModel"/>.</summary>
public class EventCreateViewModel
{
    [Required(ErrorMessage = "Názov je povinný.")]
    [StringLength(200, ErrorMessage = "Názov môže mať maximálne {1} znakov.")]
    [Display(Name = "Názov")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Popis môže mať maximálne {1} znakov.")]
    [Display(Name = "Popis")]
    public string? Description { get; set; }

    [StringLength(255, ErrorMessage = "Miesto môže mať maximálne {1} znakov.")]
    [Display(Name = "Miesto")]
    public string? Location { get; set; }

    [Required(ErrorMessage = "Začiatok je povinný.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Začiatok")]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "Koniec je povinný.")]
    [DataType(DataType.DateTime)]
    [DateAfter(nameof(StartDate))]
    [Display(Name = "Koniec")]
    public DateTime EndDate { get; set; }

    [Display(Name = "Celodenná udalosť")]
    public bool IsAllDay { get; set; }

    [EnumDataType(typeof(RecurrenceType), ErrorMessage = "Neplatný typ opakovania.")]
    [Display(Name = "Opakovanie")]
    public RecurrenceType Recurrence { get; set; } = RecurrenceType.None;

    [DataType(DataType.Date)]
    [DateAfter(nameof(StartDate), ErrorMessage = "Koniec opakovania musí byť neskôr ako začiatok udalosti.")]
    [Display(Name = "Koniec opakovania")]
    public DateTime? RecurrenceEndDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vyberte kalendár.")]
    [Display(Name = "Kalendár")]
    public int CalendarId { get; set; }

    [Display(Name = "Kategória")]
    public int? CategoryId { get; set; }

    /// <summary>
    /// Minutes before the start at which the user wants a reminder notification; null = no reminder.
    /// For a recurring event only the first occurrence is reminded.
    /// </summary>
    [Range(0, 10080, ErrorMessage = "Pripomienka môže byť najviac týždeň vopred.")]
    [Display(Name = "Pripomenúť")]
    public int? ReminderMinutes { get; set; }

    /// <summary>Calendars the user may add events to (dropdown options; not posted back).</summary>
    public IReadOnlyList<LookupItemDto> AvailableCalendars { get; set; } = [];

    /// <summary>Categories (dropdown options; not posted back).</summary>
    public IReadOnlyList<LookupItemDto> AvailableCategories { get; set; } = [];
}
