namespace CalendarApp.Application.Services.Implementations;

using System.Globalization;
using System.Linq.Expressions;
using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Domain.Interfaces;

public class AdminInvitationService : IAdminInvitationService
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
    private static readonly IReadOnlyList<Expression<Func<Invitation, object>>> Includes = [i => i.Event];

    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;
    private readonly TimeProvider _timeProvider;

    public AdminInvitationService(IUnitOfWork unitOfWork, IUserService userService, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _userService = userService;
        _timeProvider = timeProvider;
    }

    public async Task<PagedViewModel<AdminInvitationViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default)
    {
        var term = AdminPaging.Term(query.Search);
        var eventId = query.EventId;
        var userId = query.UserId;
        var status = query.Status;
        Expression<Func<Invitation, bool>> filter = i =>
            (term == null || i.Event.Title.ToLower().Contains(term))
            && (eventId == null || i.EventId == eventId)
            && (userId == null || i.InvitedUserId == userId)
            && (status == null || i.Status == status);

        var page = await _unitOfWork.Invitations.GetPagedAsync(
            filter,
            q => q.OrderByDescending(i => i.SentAt).ThenByDescending(i => i.Id),
            query.Page,
            AdminPaging.PageSize,
            Includes,
            cancellationToken);

        var users = await GetUsersAsync(page.Items, cancellationToken);
        return AdminPaging.ToPage(page, query, page.Items.Select(i => i.ToAdminViewModel(users)));
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetEventOptionsAsync(CancellationToken cancellationToken = default)
    {
        var page = await _unitOfWork.Events.GetPagedAsync(
            null, q => q.OrderByDescending(e => e.StartDate).ThenBy(e => e.Id), 1, 500, [e => e.Calendar], cancellationToken);
        return page.Items
            .Select(e => new LookupItemDto(e.Id, $"{e.Title} ({e.Calendar.Name}, {e.StartDate.ToString("MMM d, yyyy", English)})"))
            .ToList();
    }

    public async Task<ServiceResult<AdminInvitationViewModel>> GetDetailAsync(int id, CancellationToken cancellationToken = default)
    {
        var invitation = await FindAsync(id, cancellationToken);
        if (invitation is null)
        {
            return ServiceResult<AdminInvitationViewModel>.NotFound("The invitation was not found.");
        }

        var users = await GetUsersAsync([invitation], cancellationToken);
        return ServiceResult<AdminInvitationViewModel>.Success(invitation.ToAdminViewModel(users));
    }

    public async Task<ServiceResult<AdminInvitationFormViewModel>> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        var invitation = await FindAsync(id, cancellationToken);
        if (invitation is null)
        {
            return ServiceResult<AdminInvitationFormViewModel>.NotFound("The invitation was not found.");
        }

        var users = await GetUsersAsync([invitation], cancellationToken);
        return ServiceResult<AdminInvitationFormViewModel>.Success(invitation.ToAdminFormViewModel(users));
    }

    public async Task<ServiceResult<int>> CreateAsync(AdminInvitationFormViewModel model, CancellationToken cancellationToken = default)
    {
        var ev = await _unitOfWork.Events.GetEventWithDetailsAsync(model.EventId, cancellationToken);
        if (ev is null)
        {
            return ServiceResult<int>.Invalid("The event does not exist.", nameof(AdminInvitationFormViewModel.EventId));
        }

        var inviteeId = await _userService.FindUserIdByEmailAsync(model.UserEmail.Trim(), cancellationToken);
        if (inviteeId is null)
        {
            return ServiceResult<int>.Invalid("No user with this e-mail exists.", nameof(AdminInvitationFormViewModel.UserEmail));
        }

        var inviterId = ev.Calendar.OwnerId;
        if (inviteeId == inviterId)
        {
            return ServiceResult<int>.Invalid("The calendar owner cannot be invited to their own event.", nameof(AdminInvitationFormViewModel.UserEmail));
        }

        if (ev.Invitations.Any(i => i.InvitedUserId == inviteeId))
        {
            return ServiceResult<int>.Invalid("This user has already been invited to the event.", nameof(AdminInvitationFormViewModel.UserEmail));
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var invitation = new Invitation
        {
            EventId = ev.Id,
            InvitedUserId = inviteeId,
            InvitedByUserId = inviterId,
            Message = string.IsNullOrWhiteSpace(model.Message) ? null : model.Message.Trim(),
            Status = model.Status,
            SentAt = now,
            RespondedAt = model.Status == InvitationStatus.Pending ? null : now
        };

        await _unitOfWork.Invitations.AddAsync(invitation, cancellationToken);
        if (invitation.Status == InvitationStatus.Pending)
        {
            await _unitOfWork.Notifications.AddAsync(
                NotificationFactory.Create(
                    inviteeId,
                    NotificationType.EventInvitation,
                    $"You were invited to the event “{ev.Title}” ({ev.StartDate.ToString("MMM d, yyyy HH:mm", English)}).",
                    now,
                    ev.Id),
                cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult<int>.Success(invitation.Id);
    }

    public async Task<ServiceResult> UpdateAsync(AdminInvitationFormViewModel model, CancellationToken cancellationToken = default)
    {
        var invitation = await _unitOfWork.Invitations.GetByIdAsync(model.Id, cancellationToken);
        if (invitation is null)
        {
            return ServiceResult.NotFound("The invitation was not found.");
        }

        if (model.Status != invitation.Status)
        {
            invitation.Status = model.Status;
            invitation.RespondedAt = model.Status == InvitationStatus.Pending ? null : _timeProvider.GetUtcNow().UtcDateTime;
        }

        invitation.Message = string.IsNullOrWhiteSpace(model.Message) ? null : model.Message.Trim();

        _unitOfWork.Invitations.Update(invitation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var invitation = await _unitOfWork.Invitations.GetByIdAsync(id, cancellationToken);
        if (invitation is null)
        {
            return ServiceResult.NotFound("The invitation was not found.");
        }

        _unitOfWork.Invitations.Delete(invitation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    private async Task<Invitation?> FindAsync(int id, CancellationToken cancellationToken)
    {
        var page = await _unitOfWork.Invitations.GetPagedAsync(i => i.Id == id, q => q.OrderBy(i => i.Id), 1, 1, Includes, cancellationToken);
        return page.Items.FirstOrDefault();
    }

    private Task<IReadOnlyDictionary<string, UserSummaryDto>> GetUsersAsync(IEnumerable<Invitation> invitations, CancellationToken cancellationToken)
    {
        return _userService.GetUserSummariesAsync(
            invitations.SelectMany(i => new[] { i.InvitedUserId, i.InvitedByUserId }), cancellationToken);
    }
}
