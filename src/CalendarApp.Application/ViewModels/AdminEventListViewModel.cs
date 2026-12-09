namespace CalendarApp.Application.ViewModels;

using CalendarApp.Application.DTOs;

/// <summary>The Admin Area events list: a page of events plus the options of its filters.</summary>
public class AdminEventListViewModel
{
    public PagedViewModel<EventViewModel> Page { get; set; } = new();
    public IReadOnlyList<LookupItemDto> Calendars { get; set; } = [];
    public IReadOnlyList<LookupItemDto> Categories { get; set; } = [];
    public int? CalendarId { get; set; }
    public int? CategoryId { get; set; }
}
