namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Interfaces;

public class CalendarService : ICalendarService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;
    private readonly TimeProvider _timeProvider;

    public CalendarService(IUnitOfWork unitOfWork, IUserService userService, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _userService = userService;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<CalendarListItemViewModel>> GetCalendarsForUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var calendars = await CalendarAccessResolver.GetAccessibleCalendarsAsync(_unitOfWork, userId, cancellationToken);
        var owners = await _userService.GetUserSummariesAsync(calendars.Select(c => c.Calendar.OwnerId).Distinct(), cancellationToken);

        var shareIds = (await _unitOfWork.CalendarShares.GetSharesByUserIdAsync(userId, cancellationToken))
            .ToDictionary(s => s.CalendarId, s => s.Id);

        return calendars
            .Select(c =>
            {
                var item = c.Calendar.ToListItem(c.Access, owners);
                item.ShareId = c.Access == CalendarAccess.Owner ? null : shareIds.GetValueOrDefault(c.Calendar.Id);
                return item;
            })
            .ToList();
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetWritableCalendarsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var calendars = await CalendarAccessResolver.GetAccessibleCalendarsAsync(_unitOfWork, userId, cancellationToken);

        return calendars
            .Where(c => c.Access >= CalendarAccess.Write)
            .Select(c => c.Calendar.ToLookup())
            .ToList();
    }

    public async Task<ServiceResult<CalendarDetailViewModel>> GetDetailAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var calendar = await _unitOfWork.Calendars.GetCalendarWithDetailsAsync(id, cancellationToken);
        if (calendar is null)
        {
            return ServiceResult<CalendarDetailViewModel>.NotFound("The calendar was not found.");
        }

        var access = await CalendarAccessResolver.GetAccessAsync(_unitOfWork, calendar, userId, cancellationToken);
        if (access == CalendarAccess.None)
        {
            return ServiceResult<CalendarDetailViewModel>.Forbidden();
        }

        var categories = (await _unitOfWork.Categories.GetAllAsync(cancellationToken)).ToDictionary(c => c.Id);
        var shares = access >= CalendarAccess.Manage ? calendar.Shares.ToList() : [];
        var users = await _userService.GetUserSummariesAsync(
            shares.Select(s => s.SharedWithUserId).Append(calendar.OwnerId).Distinct(), cancellationToken);

        var model = new CalendarDetailViewModel
        {
            Id = calendar.Id,
            Name = calendar.Name,
            Description = calendar.Description,
            Color = calendar.Color,
            OwnerId = calendar.OwnerId,
            OwnerName = users.TryGetValue(calendar.OwnerId, out var owner) ? owner.FullName : string.Empty,
            CreatedAt = calendar.CreatedAt,
            UpdatedAt = calendar.UpdatedAt,
            Access = access,
            Events = calendar.Events
                .OrderBy(e => e.StartDate)
                .Select(e => e.ToViewModel(calendar, e.CategoryId is int categoryId ? categories.GetValueOrDefault(categoryId) : null, access >= CalendarAccess.Write))
                .ToList(),
            Shares = shares
                .OrderBy(s => s.SharedAt)
                .Select(s => s.ToViewModel(calendar, users))
                .ToList()
        };

        return ServiceResult<CalendarDetailViewModel>.Success(model);
    }

    public async Task<ServiceResult<CalendarFormViewModel>> GetForEditAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var (calendar, failure) = await GetWithAccessAsync(id, userId, CalendarAccess.Manage, cancellationToken);
        return calendar is null
            ? ServiceResult<CalendarFormViewModel>.From(failure!)
            : ServiceResult<CalendarFormViewModel>.Success(calendar.ToFormViewModel());
    }

    public async Task<ServiceResult<int>> CreateAsync(CalendarFormViewModel model, string userId, CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var calendar = new Calendar
        {
            OwnerId = userId,
            CreatedAt = now,
            UpdatedAt = now
        };
        model.ApplyTo(calendar);

        await _unitOfWork.Calendars.AddAsync(calendar, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(calendar.Id);
    }

    public async Task<ServiceResult> UpdateAsync(CalendarFormViewModel model, string userId, CancellationToken cancellationToken = default)
    {
        var (calendar, failure) = await GetWithAccessAsync(model.Id, userId, CalendarAccess.Manage, cancellationToken);
        if (calendar is null)
        {
            return failure!;
        }

        model.ApplyTo(calendar);
        calendar.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;
        _unitOfWork.Calendars.Update(calendar);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var (calendar, failure) = await GetWithAccessAsync(id, userId, CalendarAccess.Owner, cancellationToken);
        if (calendar is null)
        {
            return failure!;
        }

        _unitOfWork.Calendars.Delete(calendar);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private async Task<(Calendar? Calendar, ServiceResult? Failure)> GetWithAccessAsync(int id, string userId, CalendarAccess required, CancellationToken cancellationToken)
    {
        var calendar = await _unitOfWork.Calendars.GetByIdAsync(id, cancellationToken);
        if (calendar is null)
        {
            return (null, ServiceResult.NotFound("The calendar was not found."));
        }

        var access = await CalendarAccessResolver.GetAccessAsync(_unitOfWork, calendar, userId, cancellationToken);
        return access >= required ? (calendar, null) : (null, ServiceResult.Forbidden());
    }
}
