namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.ViewModels;

/// <summary>
/// Read access to user accounts and profile editing. Implemented in Infrastructure on top of ASP.NET Core
/// Identity, so no Identity type appears here.
/// </summary>
public interface IUserService
{
    /// <summary>The id of the user with this e-mail, or null.</summary>
    Task<string?> FindUserIdByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Number of registered users (Admin Area statistics).</summary>
    Task<int> CountUsersAsync(CancellationToken cancellationToken = default);

    /// <summary>Display data of the given users, keyed by id; unknown ids are missing from the result.</summary>
    Task<IReadOnlyDictionary<string, UserSummaryDto>> GetUserSummariesAsync(IEnumerable<string> userIds, CancellationToken cancellationToken = default);

    Task<ServiceResult<UserProfileViewModel>> GetProfileAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Updates first and last name. The password and its hash are never touched.</summary>
    Task<ServiceResult> UpdateProfileAsync(string userId, UserProfileViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Stores the web-relative path of the profile image, or clears it when <paramref name="path"/> is null.</summary>
    Task<ServiceResult> SetProfileImagePathAsync(string userId, string? path, CancellationToken cancellationToken = default);
}
