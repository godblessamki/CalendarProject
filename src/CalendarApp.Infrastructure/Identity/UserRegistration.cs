namespace CalendarApp.Infrastructure.Identity;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using Microsoft.AspNetCore.Identity;

/// <summary>Creating a self-registered user (role User); shared by the cookie registration and the API registration.</summary>
internal static class UserRegistration
{
    public static async Task<(ApplicationUser? User, IdentityResult? Failure)> CreateUserAsync(
        UserManager<ApplicationUser> userManager, TimeProvider timeProvider, RegisterViewModel model)
    {
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        var created = await userManager.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            return (null, created);
        }

        // Roles are seeded at startup (DbInitializer); without the role the account would be unusable, so undo it.
        var addedToRole = await userManager.AddToRoleAsync(user, Roles.User);
        if (!addedToRole.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return (null, addedToRole);
        }

        return (user, null);
    }
}
