namespace CalendarApp.Application.Services.Implementations;

using System.Linq.Expressions;
using CalendarApp.Application.Common;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Interfaces;

public class AdminCalendarService : IAdminCalendarService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;
    private readonly TimeProvider _timeProvider;

    public AdminCalendarService(IUnitOfWork unitOfWork, IUserService userService, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _userService = userService;
        _timeProvider = timeProvider;
    }

    public async Task<PagedViewModel<AdminCalendarListItemViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default)
    {
        var term = AdminPaging.Term(query.Search);
        var ownerId = query.UserId;
        Expression<Func<Calendar, bool>> filter = c =>
            (term == null || c.Name.ToLower().Contains(term) || (c.Description != null && c.Description.ToLower().Contains(term)))
            && (ownerId == null || c.OwnerId == ownerId);

        var page = await _unitOfWork.Calendars.GetPagedAsync(
            filter,
            q => q.OrderBy(c => c.Name).ThenBy(c => c.Id),
            query.Page,
            AdminPaging.PageSize,
            [c => c.Events, c => c.Shares],
            cancellationToken);

        var owners = await _userService.GetUserSummariesAsync(page.Items.Select(c => c.OwnerId), cancellationToken);
        return AdminPaging.ToPage(page, query, page.Items.Select(c => c.ToAdminListItem(owners)));
    }

    public async Task<ServiceResult<CalendarDetailViewModel>> GetDetailAsync(int id, CancellationToken cancellationToken = default)
    {
        var calendar = await _unitOfWork.Calendars.GetCalendarWithDetailsAsync(id, cancellationToken);
        if (calendar is null)
        {
            return ServiceResult<CalendarDetailViewModel>.NotFound("The calendar was not found.");
        }

        var categories = (await _unitOfWork.Categories.GetAllAsync(cancellationToken)).ToDictionary(c => c.Id);
        var users = await _userService.GetUserSummariesAsync(
            calendar.Shares.Select(s => s.SharedWithUserId).Append(calendar.OwnerId), cancellationToken);

        return ServiceResult<CalendarDetailViewModel>.Success(new CalendarDetailViewModel
        {
            Id = calendar.Id,
            Name = calendar.Name,
            Description = calendar.Description,
            Color = calendar.Color,
            OwnerId = calendar.OwnerId,
            OwnerName = users.TryGetValue(calendar.OwnerId, out var owner) ? owner.FullName : string.Empty,
            CreatedAt = calendar.CreatedAt,
            UpdatedAt = calendar.UpdatedAt,
            Access = CalendarAccess.Owner,
            Events = calendar.Events
                .OrderBy(e => e.StartDate)
                .Select(e => e.ToViewModel(calendar, e.CategoryId is int categoryId ? categories.GetValueOrDefault(categoryId) : null, canEdit: true))
                .ToList(),
            Shares = calendar.Shares.OrderBy(s => s.SharedAt).Select(s => s.ToViewModel(calendar, users)).ToList()
        });
    }

    public async Task<ServiceResult<AdminCalendarFormViewModel>> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        var calendar = await _unitOfWork.Calendars.GetByIdAsync(id, cancellationToken);
        if (calendar is null)
        {
            return ServiceResult<AdminCalendarFormViewModel>.NotFound("The calendar was not found.");
        }

        var users = await _userService.GetUserSummariesAsync([calendar.OwnerId], cancellationToken);
        return ServiceResult<AdminCalendarFormViewModel>.Success(calendar.ToAdminFormViewModel(users));
    }

    public async Task<ServiceResult<int>> CreateAsync(AdminCalendarFormViewModel model, CancellationToken cancellationToken = default)
    {
        var ownerId = await _userService.FindUserIdByEmailAsync(model.OwnerEmail.Trim(), cancellationToken);
        if (ownerId is null)
        {
            return ServiceResult<int>.Invalid("No user with this e-mail exists.", nameof(AdminCalendarFormViewModel.OwnerEmail));
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var calendar = new Calendar { OwnerId = ownerId, CreatedAt = now, UpdatedAt = now };
        model.ApplyTo(calendar);

        await _unitOfWork.Calendars.AddAsync(calendar, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(calendar.Id);
    }

    public async Task<ServiceResult> UpdateAsync(AdminCalendarFormViewModel model, CancellationToken cancellationToken = default)
    {
        var calendar = await _unitOfWork.Calendars.GetByIdAsync(model.Id, cancellationToken);
        if (calendar is null)
        {
            return ServiceResult.NotFound("The calendar was not found.");
        }

        var ownerId = await _userService.FindUserIdByEmailAsync(model.OwnerEmail.Trim(), cancellationToken);
        if (ownerId is null)
        {
            return ServiceResult.Invalid("No user with this e-mail exists.", nameof(AdminCalendarFormViewModel.OwnerEmail));
        }

        model.ApplyTo(calendar);
        calendar.OwnerId = ownerId;
        calendar.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;

        // The new owner needs no share of their own calendar.
        var redundantShare = await _unitOfWork.CalendarShares.GetShareAsync(calendar.Id, ownerId, cancellationToken);
        if (redundantShare is not null)
        {
            _unitOfWork.CalendarShares.Delete(redundantShare);
        }

        _unitOfWork.Calendars.Update(calendar);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var calendar = await _unitOfWork.Calendars.GetByIdAsync(id, cancellationToken);
        if (calendar is null)
        {
            return ServiceResult.NotFound("The calendar was not found.");
        }

        _unitOfWork.Calendars.Delete(calendar);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }
}
