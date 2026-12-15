namespace CalendarApp.Application.Services.Implementations;

using System.Globalization;
using CalendarApp.Application.Common;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Domain.Interfaces;

public class InvitationService : IInvitationService
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;
    private readonly TimeProvider _timeProvider;

    public InvitationService(IUnitOfWork unitOfWork, IUserService userService, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _userService = userService;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult<InviteUserViewModel>> GetInviteFormAsync(int eventId, string userId, CancellationToken cancellationToken = default)
    {
        var (ev, failure) = await GetEventWithAccessAsync(eventId, userId, CalendarAccess.Write, cancellationToken);
        return ev is null
            ? ServiceResult<InviteUserViewModel>.From(failure!)
            : ServiceResult<InviteUserViewModel>.Success(new InviteUserViewModel { EventId = ev.Id, EventTitle = ev.Title });
    }

    public async Task<ServiceResult<int>> InviteAsync(InviteUserViewModel model, string userId, CancellationToken cancellationToken = default)
    {
        var (ev, failure) = await GetEventWithAccessAsync(model.EventId, userId, CalendarAccess.Write, cancellationToken);
        if (ev is null)
        {
            return ServiceResult<int>.From(failure!);
        }

        var inviteeId = await _userService.FindUserIdByEmailAsync(model.Email.Trim(), cancellationToken);
        if (inviteeId is null)
        {
            return ServiceResult<int>.Invalid("No user with this e-mail exists.", nameof(InviteUserViewModel.Email));
        }

        if (inviteeId == userId)
        {
            return ServiceResult<int>.Invalid("You cannot invite yourself.", nameof(InviteUserViewModel.Email));
        }

        if (ev.Invitations.Any(i => i.InvitedUserId == inviteeId))
        {
            return ServiceResult<int>.Invalid("This user has already been invited to the event.", nameof(InviteUserViewModel.Email));
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var invitation = new Invitation
        {
            EventId = ev.Id,
            InvitedUserId = inviteeId,
            InvitedByUserId = userId,
            Message = string.IsNullOrWhiteSpace(model.Message) ? null : model.Message.Trim(),
            Status = InvitationStatus.Pending,
            SentAt = now
        };

        var inviter = (await _userService.GetUserSummariesAsync([userId], cancellationToken)).GetValueOrDefault(userId);
        var notification = NotificationFactory.Create(
            inviteeId,
            NotificationType.EventInvitation,
            $"{inviter?.FullName ?? "A user"} invited you to the event “{ev.Title}” ({ev.StartDate.ToString("MMM d, yyyy HH:mm", English)}).",
            now,
            ev.Id);

        await _unitOfWork.Invitations.AddAsync(invitation, cancellationToken);
        await _unitOfWork.Notifications.AddAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(invitation.Id);
    }

    public async Task<ServiceResult> RespondAsync(int invitationId, InvitationStatus response, string userId, CancellationToken cancellationToken = default)
    {
        if (response == InvitationStatus.Pending || !Enum.IsDefined(response))
        {
            return ServiceResult.Invalid("Invalid invitation response.");
        }

        var invitation = await _unitOfWork.Invitations.GetInvitationWithDetailsAsync(invitationId, cancellationToken);
        if (invitation is null)
        {
            return ServiceResult.NotFound("The invitation was not found.");
        }

        if (invitation.InvitedUserId != userId)
        {
            return ServiceResult.Forbidden();
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        invitation.Status = response;
        invitation.RespondedAt = now;
        _unitOfWork.Invitations.Update(invitation);

        var invitee = (await _userService.GetUserSummariesAsync([userId], cancellationToken)).GetValueOrDefault(userId);
        var answer = response switch
        {
            InvitationStatus.Accepted => "accepted the invitation",
            InvitationStatus.Declined => "declined the invitation",
            _ => "replied “maybe” to the invitation"
        };
        var notification = NotificationFactory.Create(
            invitation.InvitedByUserId,
            NotificationType.InvitationResponse,
            $"{invitee?.FullName ?? "A user"} {answer} for the event “{invitation.Event.Title}”.",
            now,
            invitation.EventId);
        await _unitOfWork.Notifications.AddAsync(notification, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<IReadOnlyList<InvitationViewModel>> GetInvitationsForUserAsync(string userId, bool pendingOnly = false, CancellationToken cancellationToken = default)
    {
        var invitations = pendingOnly
            ? await _unitOfWork.Invitations.GetPendingInvitationsByUserIdAsync(userId, cancellationToken)
            : await _unitOfWork.Invitations.GetInvitationsByUserIdAsync(userId, cancellationToken);

        var users = await _userService.GetUserSummariesAsync(
            invitations.Select(i => i.InvitedByUserId).Append(userId).Distinct(), cancellationToken);

        return invitations.Select(i => i.ToViewModel(i.Event, users)).ToList();
    }

    public async Task<ServiceResult<IReadOnlyList<InvitationViewModel>>> GetInvitationsForEventAsync(int eventId, string userId, CancellationToken cancellationToken = default)
    {
        var (ev, failure) = await GetEventWithAccessAsync(eventId, userId, CalendarAccess.Read, cancellationToken);
        if (ev is null)
        {
            return ServiceResult<IReadOnlyList<InvitationViewModel>>.From(failure!);
        }

        var users = await _userService.GetUserSummariesAsync(
            ev.Invitations.SelectMany(i => new[] { i.InvitedUserId, i.InvitedByUserId }).Distinct(), cancellationToken);

        IReadOnlyList<InvitationViewModel> result = ev.Invitations
            .OrderBy(i => i.SentAt)
            .Select(i => i.ToViewModel(ev, users))
            .ToList();
        return ServiceResult<IReadOnlyList<InvitationViewModel>>.Success(result);
    }

    public async Task<ServiceResult> CancelAsync(int invitationId, string userId, CancellationToken cancellationToken = default)
    {
        var invitation = await _unitOfWork.Invitations.GetInvitationWithDetailsAsync(invitationId, cancellationToken);
        if (invitation is null)
        {
            return ServiceResult.NotFound("The invitation was not found.");
        }

        if (invitation.InvitedByUserId != userId)
        {
            var access = await CalendarAccessResolver.GetAccessAsync(_unitOfWork, invitation.Event.Calendar, userId, cancellationToken);
            if (access < CalendarAccess.Write)
            {
                return ServiceResult.Forbidden();
            }
        }

        _unitOfWork.Invitations.Delete(invitation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private async Task<(Event? Event, ServiceResult? Failure)> GetEventWithAccessAsync(int eventId, string userId, CalendarAccess required, CancellationToken cancellationToken)
    {
        var ev = await _unitOfWork.Events.GetEventWithDetailsAsync(eventId, cancellationToken);
        if (ev is null)
        {
            return (null, ServiceResult.NotFound("The event was not found."));
        }

        var access = await CalendarAccessResolver.GetAccessAsync(_unitOfWork, ev.Calendar, userId, cancellationToken);
        return access >= required ? (ev, null) : (null, ServiceResult.Forbidden());
    }
}
