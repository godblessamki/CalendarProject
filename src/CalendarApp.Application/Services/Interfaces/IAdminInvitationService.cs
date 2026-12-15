namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.ViewModels;

/// <summary>Management of the event invitations of all users in the Admin Area. No ownership checks: access is decided by role authorization.</summary>
public interface IAdminInvitationService
{
    /// <summary>A page of invitations; search in the event title, filter by event, invitee (<see cref="AdminListQuery.UserId"/>) and status.</summary>
    Task<PagedViewModel<AdminInvitationViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default);

    /// <summary>Events for the filter and for the create form.</summary>
    Task<IReadOnlyList<LookupItemDto>> GetEventOptionsAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminInvitationViewModel>> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminInvitationFormViewModel>> GetForEditAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Invites the user to the event (invited by the owner of the event's calendar) and notifies them.</summary>
    Task<ServiceResult<int>> CreateAsync(AdminInvitationFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Updates status and message; event and invitee do not change.</summary>
    Task<ServiceResult> UpdateAsync(AdminInvitationFormViewModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
