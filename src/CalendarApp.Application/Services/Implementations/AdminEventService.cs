namespace CalendarApp.Application.Services.Implementations;

using System.Linq.Expressions;
using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Interfaces;

public class AdminEventService : IAdminEventService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;
    private readonly TimeProvider _timeProvider;

    public AdminEventService(IUnitOfWork unitOfWork, IUserService userService, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _userService = userService;
        _timeProvider = timeProvider;
    }

    public async Task<PagedViewModel<EventViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default)
    {
        var term = AdminPaging.Term(query.Search);
        var calendarId = query.CalendarId;
        var categoryId = query.CategoryId;
        Expression<Func<Event, bool>> filter = e =>
            (term == null || e.Title.ToLower().Contains(term) || (e.Location != null && e.Location.ToLower().Contains(term)))
            && (calendarId == null || e.CalendarId == calendarId)
            && (categoryId == null || e.CategoryId == categoryId);

        var page = await _unitOfWork.Events.GetPagedAsync(
            filter,
            q => q.OrderByDescending(e => e.StartDate).ThenBy(e => e.Id),
            query.Page,
            AdminPaging.PageSize,
            [e => e.Calendar, e => e.Category!],
            cancellationToken);

        return AdminPaging.ToPage(page, query, page.Items.Select(e => e.ToViewModel(e.Calendar, e.Category, canEdit: true)));
    }

    public async Task<AdminEventFilterOptionsDto> GetFilterOptionsAsync(CancellationToken cancellationToken = default)
    {
        var model = new EventCreateViewModel();
        await PopulateLookupsAsync(model, cancellationToken);
        return new AdminEventFilterOptionsDto(model.AvailableCalendars, model.AvailableCategories);
    }

    public async Task<ServiceResult<EventViewModel>> GetDetailAsync(int id, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetEventWithDetailsAsync(id, cancellationToken);
        if (ev is null)
        {
            return ServiceResult<EventViewModel>.NotFound("The event was not found.");
        }

        var users = await _userService.GetUserSummariesAsync(
            ev.Invitations.SelectMany(i => new[] { i.InvitedUserId, i.InvitedByUserId }), cancellationToken);

        var model = ev.ToViewModel(ev.Calendar, ev.Category, canEdit: true);
        model.Invitations = ev.Invitations.OrderBy(i => i.SentAt).Select(i => i.ToViewModel(ev, users)).ToList();
        return ServiceResult<EventViewModel>.Success(model);
    }

    public async Task<EventCreateViewModel> GetCreateModelAsync(int? calendarId = null, CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        var start = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0).AddHours(1);

        var model = new EventCreateViewModel { StartDate = start, EndDate = start.AddHours(1), CalendarId = calendarId ?? 0 };
        await PopulateLookupsAsync(model, cancellationToken);

        if (model.CalendarId == 0 || model.AvailableCalendars.All(c => c.Id != model.CalendarId))
        {
            model.CalendarId = model.AvailableCalendars.FirstOrDefault()?.Id ?? 0;
        }

        return model;
    }

    public async Task<ServiceResult<EventEditViewModel>> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(id, cancellationToken);
        if (ev is null)
        {
            return ServiceResult<EventEditViewModel>.NotFound("The event was not found.");
        }

        var model = ev.ToEditViewModel();
        await PopulateLookupsAsync(model, cancellationToken);
        return ServiceResult<EventEditViewModel>.Success(model);
    }

    public async Task PopulateLookupsAsync(EventCreateViewModel model, CancellationToken cancellationToken = default)
    {
        model.AvailableCalendars = (await _unitOfWork.Calendars.GetAllAsync(cancellationToken))
            .OrderBy(c => c.Name)
            .Select(c => c.ToLookup())
            .ToList();
        model.AvailableCategories = (await _unitOfWork.Categories.GetAllAsync(cancellationToken))
            .OrderBy(c => c.Name)
            .Select(c => c.ToLookup())
            .ToList();
    }

    public async Task<ServiceResult<int>> CreateAsync(EventCreateViewModel model, CancellationToken cancellationToken = default)
    {
        var (errors, _) = await EventRules.ValidateAsync(_unitOfWork, model, cancellationToken);
        if (errors.Count > 0)
        {
            return ServiceResult<int>.Invalid(errors);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var ev = new Event { CreatedAt = now, UpdatedAt = now };
        model.ApplyTo(ev);

        await _unitOfWork.Events.AddAsync(ev, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(ev.Id);
    }

    public async Task<ServiceResult> UpdateAsync(EventEditViewModel model, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(model.Id, cancellationToken);
        if (ev is null)
        {
            return ServiceResult.NotFound("The event was not found.");
        }

        var (errors, _) = await EventRules.ValidateAsync(_unitOfWork, model, cancellationToken);
        if (errors.Count > 0)
        {
            return ServiceResult.Invalid(errors);
        }

        model.ApplyTo(ev);
        ev.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;
        _unitOfWork.Events.Update(ev);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetByIdAsync(id, cancellationToken);
        if (ev is null)
        {
            return ServiceResult.NotFound("The event was not found.");
        }

        _unitOfWork.Events.Delete(ev);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }
}
