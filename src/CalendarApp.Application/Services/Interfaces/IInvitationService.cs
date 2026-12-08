namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Enums;

/// <summary>Invitations of users to events. Sending and answering create notifications.</summary>
public interface IInvitationService
{
    /// <summary>An empty invite form for the event; requires Write access to its calendar.</summary>
    Task<ServiceResult<InviteUserViewModel>> GetInviteFormAsync(int eventId, string userId, CancellationToken cancellationToken = default);

    /// <summary>Invites the user with the given e-mail and returns the invitation id.</summary>
    Task<ServiceResult<int>> InviteAsync(InviteUserViewModel model, string userId, CancellationToken cancellationToken = default);

    /// <summary>The invitee answers (Accepted, Declined or Tentative); the inviter is notified.</summary>
    Task<ServiceResult> RespondAsync(int invitationId, InvitationStatus response, string userId, CancellationToken cancellationToken = default);

    /// <summary>Invitations received by the user, newest first.</summary>
    Task<IReadOnlyList<InvitationViewModel>> GetInvitationsForUserAsync(string userId, bool pendingOnly = false, CancellationToken cancellationToken = default);

    /// <summary>Invitations of an event; requires Read access to its calendar.</summary>
    Task<ServiceResult<IReadOnlyList<InvitationViewModel>>> GetInvitationsForEventAsync(int eventId, string userId, CancellationToken cancellationToken = default);

    /// <summary>Cancels an invitation: by its sender or a user with Write access to the event's calendar.</summary>
    Task<ServiceResult> CancelAsync(int invitationId, string userId, CancellationToken cancellationToken = default);
}
