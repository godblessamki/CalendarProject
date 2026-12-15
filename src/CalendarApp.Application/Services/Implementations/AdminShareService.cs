namespace CalendarApp.Application.Services.Implementations;

using System.Linq.Expressions;
using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Domain.Interfaces;

public class AdminShareService : IAdminShareService
{
    private static readonly IReadOnlyList<Expression<Func<CalendarShare, object>>> Includes = [s => s.Calendar];

    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;
    private readonly TimeProvider _timeProvider;

    public AdminShareService(IUnitOfWork unitOfWork, IUserService userService, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _userService = userService;
        _timeProvider = timeProvider;
    }

    public async Task<PagedViewModel<AdminShareViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default)
    {
        var term = AdminPaging.Term(query.Search);
        var calendarId = query.CalendarId;
        var userId = query.UserId;
        var isAccepted = query.IsAccepted;
        Expression<Func<CalendarShare, bool>> filter = s =>
            (term == null || s.Calendar.Name.ToLower().Contains(term))
            && (calendarId == null || s.CalendarId == calendarId)
            && (userId == null || s.SharedWithUserId == userId)
            && (isAccepted == null || s.IsAccepted == isAccepted);

        var page = await _unitOfWork.CalendarShares.GetPagedAsync(
            filter,
            q => q.OrderByDescending(s => s.SharedAt).ThenByDescending(s => s.Id),
            query.Page,
            AdminPaging.PageSize,
            Includes,
            cancellationToken);

        var users = await GetUsersAsync(page.Items, cancellationToken);
        return AdminPaging.ToPage(page, query, page.Items.Select(s => s.ToAdminViewModel(users)));
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetCalendarOptionsAsync(CancellationToken cancellationToken = default)
    {
        return (await _unitOfWork.Calendars.GetAllAsync(cancellationToken))
            .OrderBy(c => c.Name)
            .Select(c => new LookupItemDto(c.Id, c.Name, c.Color))
            .ToList();
    }

    public async Task<ServiceResult<AdminShareViewModel>> GetDetailAsync(int id, CancellationToken cancellationToken = default)
    {
        var share = await FindAsync(id, cancellationToken);
        if (share is null)
        {
            return ServiceResult<AdminShareViewModel>.NotFound("The share was not found.");
        }

        var users = await GetUsersAsync([share], cancellationToken);
        return ServiceResult<AdminShareViewModel>.Success(share.ToAdminViewModel(users));
    }

    public async Task<ServiceResult<AdminShareFormViewModel>> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        var share = await FindAsync(id, cancellationToken);
        if (share is null)
        {
            return ServiceResult<AdminShareFormViewModel>.NotFound("The share was not found.");
        }

        var users = await GetUsersAsync([share], cancellationToken);
        return ServiceResult<AdminShareFormViewModel>.Success(share.ToAdminFormViewModel(users));
    }

    public async Task<ServiceResult<int>> CreateAsync(AdminShareFormViewModel model, CancellationToken cancellationToken = default)
    {
        var calendar = await _unitOfWork.Calendars.GetByIdAsync(model.CalendarId, cancellationToken);
        if (calendar is null)
        {
            return ServiceResult<int>.Invalid("The calendar does not exist.", nameof(AdminShareFormViewModel.CalendarId));
        }

        var recipientId = await _userService.FindUserIdByEmailAsync(model.UserEmail.Trim(), cancellationToken);
        if (recipientId is null)
        {
            return ServiceResult<int>.Invalid("No user with this e-mail exists.", nameof(AdminShareFormViewModel.UserEmail));
        }

        if (recipientId == calendar.OwnerId)
        {
            return ServiceResult<int>.Invalid("A calendar cannot be shared with its owner.", nameof(AdminShareFormViewModel.UserEmail));
        }

        if (await _unitOfWork.CalendarShares.GetShareAsync(calendar.Id, recipientId, cancellationToken) is not null)
        {
            return ServiceResult<int>.Invalid("The calendar is already shared with this user.", nameof(AdminShareFormViewModel.UserEmail));
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var share = new CalendarShare
        {
            CalendarId = calendar.Id,
            SharedWithUserId = recipientId,
            AccessLevel = model.AccessLevel,
            SharedAt = now,
            IsAccepted = model.IsAccepted
        };

        await _unitOfWork.CalendarShares.AddAsync(share, cancellationToken);
        if (!share.IsAccepted)
        {
            // Without the notification the recipient would not learn about the pending share.
            await _unitOfWork.Notifications.AddAsync(
                NotificationFactory.Create(recipientId, NotificationType.CalendarShared, $"A calendar was shared with you: “{calendar.Name}”.", now),
                cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult<int>.Success(share.Id);
    }

    public async Task<ServiceResult> UpdateAsync(AdminShareFormViewModel model, CancellationToken cancellationToken = default)
    {
        var share = await _unitOfWork.CalendarShares.GetByIdAsync(model.Id, cancellationToken);
        if (share is null)
        {
            return ServiceResult.NotFound("The share was not found.");
        }

        share.AccessLevel = model.AccessLevel;
        share.IsAccepted = model.IsAccepted;

        _unitOfWork.CalendarShares.Update(share);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var share = await _unitOfWork.CalendarShares.GetByIdAsync(id, cancellationToken);
        if (share is null)
        {
            return ServiceResult.NotFound("The share was not found.");
        }

        _unitOfWork.CalendarShares.Delete(share);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    private async Task<CalendarShare?> FindAsync(int id, CancellationToken cancellationToken)
    {
        var page = await _unitOfWork.CalendarShares.GetPagedAsync(s => s.Id == id, q => q.OrderBy(s => s.Id), 1, 1, Includes, cancellationToken);
        return page.Items.FirstOrDefault();
    }

    private Task<IReadOnlyDictionary<string, UserSummaryDto>> GetUsersAsync(IEnumerable<CalendarShare> shares, CancellationToken cancellationToken)
    {
        var shareList = shares.ToList();
        return _userService.GetUserSummariesAsync(
            shareList.Select(s => s.SharedWithUserId).Concat(shareList.Select(s => s.Calendar.OwnerId)), cancellationToken);
    }
}
