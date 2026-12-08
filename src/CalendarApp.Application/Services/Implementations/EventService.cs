namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.Common;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Domain.Interfaces;

public class EventService : IEventService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;
    private readonly TimeProvider _timeProvider;

    public EventService(IUnitOfWork unitOfWork, IUserService userService, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _userService = userService;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult<EventViewModel>> GetDetailAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetEventWithDetailsAsync(id, cancellationToken);
        if (ev is null)
        {
            return ServiceResult<EventViewModel>.NotFound("Udalosť sa nenašla.");
        }

        var access = await CalendarAccessResolver.GetAccessAsync(_unitOfWork, ev.Calendar, userId, cancellationToken);
        var isInvited = ev.Invitations.Any(i => i.InvitedUserId == userId);
        if (access == CalendarAccess.None && !isInvited)
        {
            return ServiceResult<EventViewModel>.Forbidden();
        }

        var users = await _userService.GetUserSummariesAsync(
            ev.Invitations.SelectMany(i => new[] { i.InvitedUserId, i.InvitedByUserId }).Distinct(), cancellationToken);

        var model = ev.ToViewModel(ev.Calendar, ev.Category, access >= CalendarAccess.Write);
        model.Invitations = ev.Invitations
            .OrderBy(i => i.SentAt)
            .Select(i => i.ToViewModel(ev, users))
            .ToList();

        return ServiceResult<EventViewModel>.Success(model);
    }

    public async Task<EventCreateViewModel> GetCreateModelAsync(string userId, int? calendarId = null, DateTime? start = null, CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        var defaultStart = start ?? new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0).AddHours(1);

        var model = new EventCreateViewModel
        {
            StartDate = defaultStart,
            EndDate = defaultStart.AddHours(1),
            CalendarId = calendarId ?? 0
        };
        await PopulateLookupsAsync(model, userId, cancellationToken);

        if (model.CalendarId == 0 || model.AvailableCalendars.All(c => c.Id != model.CalendarId))
        {
            model.CalendarId = model.AvailableCalendars.FirstOrDefault()?.Id ?? 0;
        }

        return model;
    }

    public async Task<ServiceResult<EventEditViewModel>> GetForEditAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var (ev, failure) = await GetWritableEventAsync(id, userId, cancellationToken);
        if (ev is null)
        {
            return ServiceResult<EventEditViewModel>.From(failure!);
        }

        var model = ev.ToEditViewModel();
        await PopulateLookupsAsync(model, userId, cancellationToken);
        return ServiceResult<EventEditViewModel>.Success(model);
    }

    public async Task PopulateLookupsAsync(EventCreateViewModel model, string userId, CancellationToken cancellationToken = default)
    {
        var calendars = await CalendarAccessResolver.GetAccessibleCalendarsAsync(_unitOfWork, userId, cancellationToken);
        model.AvailableCalendars = calendars
            .Where(c => c.Access >= CalendarAccess.Write)
            .Select(c => c.Calendar.ToLookup())
            .ToList();

        var categories = await _unitOfWork.Categories.GetAllAsync(cancellationToken);
        model.AvailableCategories = categories
            .OrderBy(c => c.Name)
            .Select(c => c.ToLookup())
            .ToList();
    }

    public async Task<ServiceResult<int>> CreateAsync(EventCreateViewModel model, string userId, CancellationToken cancellationToken = default)
    {
        var failure = await ValidateAsync(model, userId, cancellationToken);
        if (failure is not null)
        {
            return ServiceResult<int>.From(failure);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var ev = new Event { CreatedAt = now, UpdatedAt = now };
        model.ApplyTo(ev);

        await _unitOfWork.Events.AddAsync(ev, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(ev.Id);
    }

    public async Task<ServiceResult> UpdateAsync(EventEditViewModel model, string userId, CancellationToken cancellationToken = default)
    {
        var (ev, failure) = await GetWritableEventAsync(model.Id, userId, cancellationToken);
        if (ev is null)
        {
            return failure!;
        }

        failure = await ValidateAsync(model, userId, cancellationToken);
        if (failure is not null)
        {
            return failure;
        }

        model.ApplyTo(ev);
        ev.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;
        _unitOfWork.Events.Update(ev);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var (ev, failure) = await GetWritableEventAsync(id, userId, cancellationToken);
        if (ev is null)
        {
            return failure!;
        }

        _unitOfWork.Events.Delete(ev);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<IReadOnlyList<EventOccurrenceViewModel>> GetOccurrencesAsync(string userId, DateTime from, DateTime to, IReadOnlyCollection<int>? calendarIds = null, CancellationToken cancellationToken = default)
    {
        var calendars = await CalendarAccessResolver.GetAccessibleCalendarsAsync(_unitOfWork, userId, cancellationToken);
        var ids = calendars
            .Select(c => c.Calendar.Id)
            .Where(id => calendarIds is null || calendarIds.Contains(id))
            .ToList();

        var events = await _unitOfWork.Events.GetEventsForCalendarsInRangeAsync(ids, from, to, cancellationToken);

        return events
            .SelectMany(ev => RecurrenceExpander.Expand(ev, from, to).Select(o => ev.ToOccurrence(o.Start, o.End)))
            .OrderBy(o => o.Start)
            .ThenBy(o => o.Title)
            .ToList();
    }

    public async Task<IReadOnlyList<EventOccurrenceViewModel>> GetUpcomingAsync(string userId, int days = 7, int max = 10, CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        var occurrences = await GetOccurrencesAsync(userId, now, now.AddDays(days), cancellationToken: cancellationToken);
        return occurrences.Take(max).ToList();
    }

    /// <summary>Business rules shared by create and edit (repeats the ViewModel validation for non-MVC callers).</summary>
    private async Task<ServiceResult?> ValidateAsync(EventCreateViewModel model, string userId, CancellationToken cancellationToken)
    {
        var errors = new List<ServiceError>();

        if (model.EndDate <= model.StartDate)
        {
            errors.Add(new ServiceError("Koniec musí byť neskôr ako Začiatok.", nameof(EventCreateViewModel.EndDate)));
        }

        if (model.Recurrence != RecurrenceType.None && model.RecurrenceEndDate is DateTime recurrenceEnd && recurrenceEnd <= model.StartDate)
        {
            errors.Add(new ServiceError("Koniec opakovania musí byť neskôr ako začiatok udalosti.", nameof(EventCreateViewModel.RecurrenceEndDate)));
        }

        if (model.CategoryId is int categoryId && await _unitOfWork.Categories.GetByIdAsync(categoryId, cancellationToken) is null)
        {
            errors.Add(new ServiceError("Vybraná kategória neexistuje.", nameof(EventCreateViewModel.CategoryId)));
        }

        var calendar = await _unitOfWork.Calendars.GetByIdAsync(model.CalendarId, cancellationToken);
        if (calendar is null)
        {
            errors.Add(new ServiceError("Vybraný kalendár neexistuje.", nameof(EventCreateViewModel.CalendarId)));
        }

        if (errors.Count > 0)
        {
            return ServiceResult.Invalid(errors);
        }

        var access = await CalendarAccessResolver.GetAccessAsync(_unitOfWork, calendar!, userId, cancellationToken);
        return access >= CalendarAccess.Write
            ? null
            : ServiceResult.Forbidden("Do vybraného kalendára nemôžete pridávať udalosti.");
    }

    private async Task<(Event? Event, ServiceResult? Failure)> GetWritableEventAsync(int id, string userId, CancellationToken cancellationToken)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(id, cancellationToken);
        if (ev is null)
        {
            return (null, ServiceResult.NotFound("Udalosť sa nenašla."));
        }

        var calendar = await _unitOfWork.Calendars.GetByIdAsync(ev.CalendarId, cancellationToken);
        var access = calendar is null
            ? CalendarAccess.None
            : await CalendarAccessResolver.GetAccessAsync(_unitOfWork, calendar, userId, cancellationToken);

        return access >= CalendarAccess.Write ? (ev, null) : (null, ServiceResult.Forbidden());
    }
}
