namespace CalendarApp.Infrastructure.Identity;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// <see cref="IAdminUserService"/> on top of <see cref="UserManager{TUser}"/>. The password hash is never read
/// into a ViewModel and never changed here; a password is only passed to <c>CreateAsync</c> for a new user.
/// </summary>
public class AdminUserService : IAdminUserService
{
    private const int PageSize = 15;

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public AdminUserService(UserManager<ApplicationUser> userManager, ApplicationDbContext context, TimeProvider timeProvider)
    {
        _userManager = userManager;
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<PagedViewModel<AdminUserListItemViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default)
    {
        var users = _userManager.Users;

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            users = users.Where(u => (u.Email ?? string.Empty).ToLower().Contains(term)
                || u.FirstName.ToLower().Contains(term)
                || u.LastName.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var inRole = (await _userManager.GetUsersInRoleAsync(query.Role)).Select(u => u.Id).ToList();
            users = users.Where(u => inRole.Contains(u.Id));
        }

        var total = await users.CountAsync(cancellationToken);
        var page = Math.Max(1, query.Page);
        var items = await users
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ThenBy(u => u.Email)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        var result = new List<AdminUserListItemViewModel>();
        foreach (var user in items)
        {
            result.Add(await ToListItemAsync(user));
        }

        return new PagedViewModel<AdminUserListItemViewModel>
        {
            Items = result,
            Page = page,
            PageSize = PageSize,
            TotalCount = total,
            Search = query.Search
        };
    }

    public async Task<ServiceResult<AdminUserListItemViewModel>> GetDetailAsync(string id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id);
        return user is null
            ? ServiceResult<AdminUserListItemViewModel>.NotFound("The user was not found.")
            : ServiceResult<AdminUserListItemViewModel>.Success(await ToListItemAsync(user));
    }

    public async Task<ServiceResult<AdminUserFormViewModel>> GetForEditAsync(string id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return ServiceResult<AdminUserFormViewModel>.NotFound("The user was not found.");
        }

        return ServiceResult<AdminUserFormViewModel>.Success(new AdminUserFormViewModel
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Roles = (await _userManager.GetRolesAsync(user)).ToList()
        });
    }

    public async Task<ServiceResult<string>> CreateAsync(AdminUserFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            return ServiceResult<string>.Invalid("The initial password is required.", nameof(AdminUserFormViewModel.Password));
        }

        var roles = NormalizeRoles(model.Roles);
        if (roles.Count == 0)
        {
            roles.Add(Roles.User);
        }

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
        };

        var created = await _userManager.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            return ServiceResult<string>.Invalid(ToErrors(created));
        }

        var added = await _userManager.AddToRolesAsync(user, roles);
        if (!added.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return ServiceResult<string>.Invalid(ToErrors(added));
        }

        return ServiceResult<string>.Success(user.Id);
    }

    public async Task<ServiceResult> UpdateAsync(AdminUserFormViewModel model, string currentUserId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user is null)
        {
            return ServiceResult.NotFound("The user was not found.");
        }

        var roles = NormalizeRoles(model.Roles);
        if (roles.Count == 0)
        {
            return ServiceResult.Invalid("Select at least one role.", nameof(AdminUserFormViewModel.Roles));
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        var losesAdmin = currentRoles.Contains(Roles.Admin) && !roles.Contains(Roles.Admin);
        if (losesAdmin)
        {
            if (user.Id == currentUserId)
            {
                return ServiceResult.Invalid("You cannot remove the Administrator role from your own account.", nameof(AdminUserFormViewModel.Roles));
            }

            if (await IsLastAdminAsync(user))
            {
                return ServiceResult.Invalid("The role cannot be removed from the last administrator.", nameof(AdminUserFormViewModel.Roles));
            }
        }

        var email = model.Email.Trim();
        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            var emailResult = await _userManager.SetEmailAsync(user, email);
            if (!emailResult.Succeeded)
            {
                return ServiceResult.Invalid(ToErrors(emailResult));
            }

            var nameResult = await _userManager.SetUserNameAsync(user, email);
            if (!nameResult.Succeeded)
            {
                return ServiceResult.Invalid(ToErrors(nameResult));
            }
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        var updated = await _userManager.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            return ServiceResult.Invalid(ToErrors(updated));
        }

        var toRemove = currentRoles.Except(roles).ToList();
        var toAdd = roles.Except(currentRoles).ToList();
        if (toRemove.Count > 0)
        {
            var removed = await _userManager.RemoveFromRolesAsync(user, toRemove);
            if (!removed.Succeeded)
            {
                return ServiceResult.Invalid(ToErrors(removed));
            }
        }

        if (toAdd.Count > 0)
        {
            var added = await _userManager.AddToRolesAsync(user, toAdd);
            if (!added.Succeeded)
            {
                return ServiceResult.Invalid(ToErrors(added));
            }
        }

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(string id, string currentUserId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return ServiceResult.NotFound("The user was not found.");
        }

        if (user.Id == currentUserId)
        {
            return ServiceResult.Invalid("Your own account cannot be deleted.");
        }

        if (await _userManager.IsInRoleAsync(user, Roles.Admin) && await IsLastAdminAsync(user))
        {
            return ServiceResult.Invalid("The last administrator cannot be deleted.");
        }

        // The user's notifications, invitations and received shares do not cascade from the user in the database
        // (SQL Server allows only one cascade path; they already cascade from calendars and events), so remove
        // them here, together with the user in one transaction. The user's own calendars cascade in the database.
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        await _context.Notifications.Where(n => n.UserId == id).ExecuteDeleteAsync(cancellationToken);
        await _context.Invitations.Where(i => i.InvitedUserId == id).ExecuteDeleteAsync(cancellationToken);
        await _context.CalendarShares.Where(s => s.SharedWithUserId == id).ExecuteDeleteAsync(cancellationToken);

        var deleted = await _userManager.DeleteAsync(user);
        if (!deleted.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return ServiceResult.Invalid(ToErrors(deleted));
        }

        await transaction.CommitAsync(cancellationToken);
        return ServiceResult.Success();
    }

    private async Task<bool> IsLastAdminAsync(ApplicationUser user)
    {
        var admins = await _userManager.GetUsersInRoleAsync(Roles.Admin);
        return admins.All(a => a.Id == user.Id);
    }

    private async Task<AdminUserListItemViewModel> ToListItemAsync(ApplicationUser user) => new()
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        FirstName = user.FirstName,
        LastName = user.LastName,
        CreatedAt = user.CreatedAt,
        Roles = (await _userManager.GetRolesAsync(user)).Order().ToList()
    };

    /// <summary>Only known role names, without duplicates.</summary>
    private static List<string> NormalizeRoles(IEnumerable<string>? roles)
        => (roles ?? []).Where(Roles.All.Contains).Distinct().ToList();

    private static IEnumerable<ServiceError> ToErrors(IdentityResult result)
        => result.Errors.Select(e => new ServiceError(e.Description, FieldOf(e.Code)));

    private static string? FieldOf(string code) => code switch
    {
        nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName) or nameof(IdentityErrorDescriber.InvalidEmail)
            or nameof(IdentityErrorDescriber.InvalidUserName) => nameof(AdminUserFormViewModel.Email),
        _ when code.StartsWith("Password", StringComparison.Ordinal) => nameof(AdminUserFormViewModel.Password),
        _ => null
    };
}
