namespace CalendarApp.Infrastructure.Identity;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

/// <summary><see cref="IUserService"/> on top of ASP.NET Core Identity's <see cref="UserManager{TUser}"/>.</summary>
public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<string?> FindUserIdByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        return user?.Id;
    }

    public async Task<int> CountUsersAsync(CancellationToken cancellationToken = default)
    {
        return await _userManager.Users.CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, UserSummaryDto>> GetUserSummariesAsync(IEnumerable<string> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<string, UserSummaryDto>();
        }

        return await _userManager.Users
            .Where(u => ids.Contains(u.Id))
            .Select(u => new UserSummaryDto(u.Id, u.Email ?? string.Empty, u.FirstName, u.LastName, u.ProfileImagePath))
            .ToDictionaryAsync(u => u.Id, cancellationToken);
    }

    public async Task<ServiceResult<UserProfileViewModel>> GetProfileAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult<UserProfileViewModel>.NotFound("Používateľ sa nenašiel.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        return ServiceResult<UserProfileViewModel>.Success(new UserProfileViewModel
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            ProfileImagePath = user.ProfileImagePath,
            CreatedAt = user.CreatedAt,
            Roles = roles.ToList()
        });
    }

    public async Task<ServiceResult> UpdateProfileAsync(string userId, UserProfileViewModel model, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult.NotFound("Používateľ sa nenašiel.");
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();

        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded
            ? ServiceResult.Success()
            : ServiceResult.Invalid(result.Errors.Select(e => new ServiceError(e.Description)));
    }

    public async Task<ServiceResult> SetProfileImagePathAsync(string userId, string? path, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult.NotFound("Používateľ sa nenašiel.");
        }

        user.ProfileImagePath = path;

        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded
            ? ServiceResult.Success()
            : ServiceResult.Invalid(result.Errors.Select(e => new ServiceError(e.Description)));
    }
}
