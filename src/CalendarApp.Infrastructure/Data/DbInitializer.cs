namespace CalendarApp.Infrastructure.Data;

using CalendarApp.Application.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

/// <summary>Seeds data the application needs at startup. Users and sample data follow in issue #17.</summary>
public static class DbInitializer
{
    /// <summary>Creates the Admin, Manager and User roles when they are missing.</summary>
    public static async Task SeedRolesAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Role '{role}' could not be created: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                }
            }
        }
    }
}
