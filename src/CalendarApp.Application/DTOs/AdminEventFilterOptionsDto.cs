namespace CalendarApp.Application.DTOs;

/// <summary>Dropdown options of the Admin Area events list filters.</summary>
public sealed record AdminEventFilterOptionsDto(IReadOnlyList<LookupItemDto> Calendars, IReadOnlyList<LookupItemDto> Categories);
