namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.Common;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Domain.Interfaces;

public class CalendarShareService : ICalendarShareService
{
    private const string ManageOnlyByOwnerMessage = "Úroveň prístupu Spravovať môže udeliť alebo zmeniť iba vlastník kalendára.";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;
    private readonly TimeProvider _timeProvider;

    public CalendarShareService(IUnitOfWork unitOfWork, IUserService userService, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _userService = userService;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult<IReadOnlyList<CalendarShareViewModel>>> GetSharesForCalendarAsync(int calendarId, string userId, CancellationToken cancellationToken = default)
    {
        var (calendar, _, failure) = await GetCalendarWithAccessAsync(calendarId, userId, CalendarAccess.Manage, cancellationToken);
        if (calendar is null)
        {
            return ServiceResult<IReadOnlyList<CalendarShareViewModel>>.From(failure!);
        }

        var shares = await _unitOfWork.CalendarShares.GetSharesByCalendarIdAsync(calendarId, cancellationToken);
        var users = await _userService.GetUserSummariesAsync(
            shares.Select(s => s.SharedWithUserId).Append(calendar.OwnerId).Distinct(), cancellationToken);

        IReadOnlyList<CalendarShareViewModel> result = shares
            .OrderBy(s => s.SharedAt)
            .Select(s => s.ToViewModel(calendar, users))
            .ToList();
        return ServiceResult<IReadOnlyList<CalendarShareViewModel>>.Success(result);
    }

    public async Task<IReadOnlyList<CalendarShareViewModel>> GetPendingSharesAsync(string userId, CancellationToken cancellationToken = default)
    {
        var shares = (await _unitOfWork.CalendarShares.GetSharesByUserIdAsync(userId, cancellationToken))
            .Where(s => !s.IsAccepted)
            .ToList();
        var users = await _userService.GetUserSummariesAsync(
            shares.Select(s => s.Calendar.OwnerId).Append(userId).Distinct(), cancellationToken);

        return shares
            .OrderByDescending(s => s.SharedAt)
            .Select(s => s.ToViewModel(s.Calendar, users))
            .ToList();
    }

    public async Task<ServiceResult<ShareCalendarViewModel>> GetShareFormAsync(int calendarId, string userId, CancellationToken cancellationToken = default)
    {
        var (calendar, access, failure) = await GetCalendarWithAccessAsync(calendarId, userId, CalendarAccess.Manage, cancellationToken);
        return calendar is null
            ? ServiceResult<ShareCalendarViewModel>.From(failure!)
            : ServiceResult<ShareCalendarViewModel>.Success(new ShareCalendarViewModel
            {
                CalendarId = calendar.Id,
                CalendarName = calendar.Name,
                CanGrantManage = access == CalendarAccess.Owner
            });
    }

    public async Task<ServiceResult<int>> ShareAsync(ShareCalendarViewModel model, string userId, CancellationToken cancellationToken = default)
    {
        var (calendar, access, failure) = await GetCalendarWithAccessAsync(model.CalendarId, userId, CalendarAccess.Manage, cancellationToken);
        if (calendar is null)
        {
            return ServiceResult<int>.From(failure!);
        }

        if (model.AccessLevel == ShareAccessLevel.Manage && access != CalendarAccess.Owner)
        {
            return ServiceResult<int>.Forbidden(ManageOnlyByOwnerMessage);
        }

        var recipientId = await _userService.FindUserIdByEmailAsync(model.Email.Trim(), cancellationToken);
        if (recipientId is null)
        {
            return ServiceResult<int>.Invalid("Používateľ s týmto e-mailom neexistuje.", nameof(ShareCalendarViewModel.Email));
        }

        if (recipientId == calendar.OwnerId)
        {
            return ServiceResult<int>.Invalid("Kalendár nemožno zdieľať s jeho vlastníkom.", nameof(ShareCalendarViewModel.Email));
        }

        if (await _unitOfWork.CalendarShares.GetShareAsync(calendar.Id, recipientId, cancellationToken) is not null)
        {
            return ServiceResult<int>.Invalid("S týmto používateľom je kalendár už zdieľaný.", nameof(ShareCalendarViewModel.Email));
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var share = new CalendarShare
        {
            CalendarId = calendar.Id,
            SharedWithUserId = recipientId,
            AccessLevel = model.AccessLevel,
            SharedAt = now,
            IsAccepted = false
        };

        var sharer = (await _userService.GetUserSummariesAsync([userId], cancellationToken)).GetValueOrDefault(userId);
        var notification = NotificationFactory.Create(
            recipientId,
            NotificationType.CalendarShared,
            $"{sharer?.FullName ?? "Používateľ"} s vami zdieľal kalendár „{calendar.Name}“.",
            now);

        // Share and notification are committed together by one SaveChangesAsync (Unit of Work).
        await _unitOfWork.CalendarShares.AddAsync(share, cancellationToken);
        await _unitOfWork.Notifications.AddAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(share.Id);
    }

    public async Task<ServiceResult> AcceptAsync(int shareId, string userId, CancellationToken cancellationToken = default)
    {
        var (share, failure) = await GetRecipientShareAsync(shareId, userId, cancellationToken);
        if (share is null)
        {
            return failure!;
        }

        if (!share.IsAccepted)
        {
            share.IsAccepted = true;
            _unitOfWork.CalendarShares.Update(share);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeclineAsync(int shareId, string userId, CancellationToken cancellationToken = default)
    {
        var (share, failure) = await GetRecipientShareAsync(shareId, userId, cancellationToken);
        if (share is null)
        {
            return failure!;
        }

        _unitOfWork.CalendarShares.Delete(share);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAccessLevelAsync(int shareId, ShareAccessLevel accessLevel, string userId, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(accessLevel))
        {
            return ServiceResult.Invalid("Neplatná úroveň prístupu.");
        }

        var share = await _unitOfWork.CalendarShares.GetByIdAsync(shareId, cancellationToken);
        if (share is null)
        {
            return ServiceResult.NotFound("Zdieľanie sa nenašlo.");
        }

        var (calendar, access, failure) = await GetCalendarWithAccessAsync(share.CalendarId, userId, CalendarAccess.Manage, cancellationToken);
        if (calendar is null)
        {
            return failure!;
        }

        if ((accessLevel == ShareAccessLevel.Manage || share.AccessLevel == ShareAccessLevel.Manage) && access != CalendarAccess.Owner)
        {
            return ServiceResult.Forbidden(ManageOnlyByOwnerMessage);
        }

        share.AccessLevel = accessLevel;
        _unitOfWork.CalendarShares.Update(share);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RevokeAsync(int shareId, string userId, CancellationToken cancellationToken = default)
    {
        var share = await _unitOfWork.CalendarShares.GetByIdAsync(shareId, cancellationToken);
        if (share is null)
        {
            return ServiceResult.NotFound("Zdieľanie sa nenašlo.");
        }

        // The recipient may always leave a calendar shared with them.
        if (share.SharedWithUserId != userId)
        {
            var (calendar, access, failure) = await GetCalendarWithAccessAsync(share.CalendarId, userId, CalendarAccess.Manage, cancellationToken);
            if (calendar is null)
            {
                return failure!;
            }

            if (share.AccessLevel == ShareAccessLevel.Manage && access != CalendarAccess.Owner)
            {
                return ServiceResult.Forbidden(ManageOnlyByOwnerMessage);
            }
        }

        _unitOfWork.CalendarShares.Delete(share);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private async Task<(Calendar? Calendar, CalendarAccess Access, ServiceResult? Failure)> GetCalendarWithAccessAsync(int calendarId, string userId, CalendarAccess required, CancellationToken cancellationToken)
    {
        var calendar = await _unitOfWork.Calendars.GetByIdAsync(calendarId, cancellationToken);
        if (calendar is null)
        {
            return (null, CalendarAccess.None, ServiceResult.NotFound("Kalendár sa nenašiel."));
        }

        var access = await CalendarAccessResolver.GetAccessAsync(_unitOfWork, calendar, userId, cancellationToken);
        return access >= required
            ? (calendar, access, null)
            : (null, access, ServiceResult.Forbidden());
    }

    private async Task<(CalendarShare? Share, ServiceResult? Failure)> GetRecipientShareAsync(int shareId, string userId, CancellationToken cancellationToken)
    {
        var share = await _unitOfWork.CalendarShares.GetByIdAsync(shareId, cancellationToken);
        if (share is null)
        {
            return (null, ServiceResult.NotFound("Zdieľanie sa nenašlo."));
        }

        return share.SharedWithUserId == userId ? (share, null) : (null, ServiceResult.Forbidden());
    }
}
