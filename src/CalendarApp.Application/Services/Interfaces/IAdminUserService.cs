namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;

/// <summary>
/// User management in the Admin Area (Admin role only). Implemented in Infrastructure on top of Identity.
/// It never exposes or changes password hashes; a password can only be set when a user is created.
/// </summary>
public interface IAdminUserService
{
    /// <summary>A page of users; search in e-mail and name, filter by role (<see cref="AdminListQuery.Role"/>).</summary>
    Task<PagedViewModel<AdminUserListItemViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminUserListItemViewModel>> GetDetailAsync(string id, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminUserFormViewModel>> GetForEditAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Creates a user with the initial password and the chosen roles (User when none is chosen).</summary>
    Task<ServiceResult<string>> CreateAsync(AdminUserFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Updates e-mail, name and roles. <paramref name="currentUserId"/> cannot remove their own Admin role; the last Admin cannot be demoted.</summary>
    Task<ServiceResult> UpdateAsync(AdminUserFormViewModel model, string currentUserId, CancellationToken cancellationToken = default);

    /// <summary>Deletes the user with their data. Not allowed for <paramref name="currentUserId"/> or the last Admin.</summary>
    Task<ServiceResult> DeleteAsync(string id, string currentUserId, CancellationToken cancellationToken = default);
}
