namespace CalendarApp.Application.Mapping;

using CalendarApp.Application.DTOs;
using CalendarApp.Application.ViewModels;

/// <summary>Hand-written mapping between the Web API DTOs and the ViewModels the services work with.</summary>
public static class ApiMappings
{
    public static CalendarApiDto ToApiDto(this CalendarListItemViewModel calendar) => new()
    {
        Id = calendar.Id,
        Name = calendar.Name,
        Description = calendar.Description,
        Color = calendar.Color,
        OwnerId = calendar.OwnerId,
        OwnerName = calendar.OwnerName,
        Access = calendar.Access.ToString()
    };

    public static CalendarApiDto ToApiDto(this CalendarDetailViewModel calendar) => new()
    {
        Id = calendar.Id,
        Name = calendar.Name,
        Description = calendar.Description,
        Color = calendar.Color,
        OwnerId = calendar.OwnerId,
        OwnerName = calendar.OwnerName,
        Access = calendar.Access.ToString()
    };

    public static CalendarFormViewModel ToFormViewModel(this CalendarApiDto dto, int id) => new()
    {
        Id = id,
        Name = dto.Name,
        Description = dto.Description,
        Color = dto.Color
    };

    public static EventApiDto ToApiDto(this EventViewModel ev) => new()
    {
        Id = ev.Id,
        Title = ev.Title,
        Description = ev.Description,
        Location = ev.Location,
        StartDate = ev.StartDate,
        EndDate = ev.EndDate,
        IsAllDay = ev.IsAllDay,
        Recurrence = ev.Recurrence,
        RecurrenceEndDate = ev.RecurrenceEndDate,
        CalendarId = ev.CalendarId,
        CalendarName = ev.CalendarName,
        CategoryId = ev.CategoryId,
        CategoryName = ev.CategoryName,
        CanEdit = ev.CanEdit
    };

    public static EventCreateViewModel ToCreateViewModel(this EventApiDto dto) => dto.ToViewModel(new EventCreateViewModel());

    public static EventEditViewModel ToEditViewModel(this EventApiDto dto, int id)
    {
        var model = dto.ToViewModel(new EventEditViewModel());
        model.Id = id;
        return model;
    }

    private static T ToViewModel<T>(this EventApiDto dto, T model) where T : EventCreateViewModel
    {
        model.Title = dto.Title;
        model.Description = dto.Description;
        model.Location = dto.Location;
        model.StartDate = dto.StartDate;
        model.EndDate = dto.EndDate;
        model.IsAllDay = dto.IsAllDay;
        model.Recurrence = dto.Recurrence;
        model.RecurrenceEndDate = dto.RecurrenceEndDate;
        model.CalendarId = dto.CalendarId;
        model.CategoryId = dto.CategoryId;
        model.ReminderMinutes = dto.ReminderMinutes;
        return model;
    }

    public static ShareCalendarViewModel ToViewModel(this ShareCalendarRequestDto dto, int calendarId) => new()
    {
        CalendarId = calendarId,
        Email = dto.Email,
        AccessLevel = dto.AccessLevel
    };

    public static InviteUserViewModel ToViewModel(this InviteUserRequestDto dto, int eventId) => new()
    {
        EventId = eventId,
        Email = dto.Email,
        Message = dto.Message
    };
}
