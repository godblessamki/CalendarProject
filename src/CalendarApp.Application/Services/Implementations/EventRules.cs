namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Domain.Interfaces;

/// <summary>Business rules of an event form shared by the user-facing and the Admin Area event services.</summary>
internal static class EventRules
{
    /// <summary>The default start of a new event: the next full hour.</summary>
    public static DateTime NextFullHour(DateTime now) => new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0).AddHours(1);

    /// <summary>Keeps the chosen calendar when it is offered, otherwise picks the first offered one (0 when none).</summary>
    public static void SelectAvailableCalendar(EventCreateViewModel model)
    {
        if (model.CalendarId == 0 || model.AvailableCalendars.All(c => c.Id != model.CalendarId))
        {
            model.CalendarId = model.AvailableCalendars.FirstOrDefault()?.Id ?? 0;
        }
    }

    /// <summary>Checks dates, category and calendar; also returns the calendar (null when it does not exist).</summary>
    public static async Task<(List<ServiceError> Errors, Calendar? Calendar)> ValidateAsync(IUnitOfWork unitOfWork, EventCreateViewModel model, CancellationToken cancellationToken)
    {
        var errors = new List<ServiceError>();

        if (model.EndDate <= model.StartDate)
        {
            errors.Add(new ServiceError("The end must be after the start.", nameof(EventCreateViewModel.EndDate)));
        }

        if (model.Recurrence != RecurrenceType.None && model.RecurrenceEndDate is DateTime recurrenceEnd && recurrenceEnd <= model.StartDate)
        {
            errors.Add(new ServiceError("The recurrence end must be after the start of the event.", nameof(EventCreateViewModel.RecurrenceEndDate)));
        }

        if (model.CategoryId is int categoryId && await unitOfWork.Categories.GetByIdAsync(categoryId, cancellationToken) is null)
        {
            errors.Add(new ServiceError("The selected category does not exist.", nameof(EventCreateViewModel.CategoryId)));
        }

        var calendar = await unitOfWork.Calendars.GetByIdAsync(model.CalendarId, cancellationToken);
        if (calendar is null)
        {
            errors.Add(new ServiceError("The selected calendar does not exist.", nameof(EventCreateViewModel.CalendarId)));
        }

        return (errors, calendar);
    }
}
