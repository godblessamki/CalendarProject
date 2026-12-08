namespace CalendarApp.Infrastructure.Data;

using CalendarApp.Application.Common;
using CalendarApp.Infrastructure.Data.Seeding;
using CalendarApp.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Prepares the database at startup: applies migrations, creates the roles and (optionally) seeds demo data.
/// Every step is idempotent, so it runs safely on every start.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, DatabaseInitializationOptions options, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var context = provider.GetRequiredService<ApplicationDbContext>();

        if (options.ApplyMigrations)
        {
            await context.Database.MigrateAsync(cancellationToken);
        }

        await SeedRolesAsync(provider.GetRequiredService<RoleManager<IdentityRole>>());

        if (!options.SeedDemoData)
        {
            return;
        }

        var timeProvider = provider.GetService<TimeProvider>() ?? TimeProvider.System;

        await DemoData.SeedCategoriesAsync(context, cancellationToken);
        var users = await DemoData.SeedUsersAsync(provider.GetRequiredService<UserManager<ApplicationUser>>(), timeProvider);
        await DemoData.SeedContentAsync(context, users, timeProvider, cancellationToken);
    }

    /// <summary>Creates the Admin, Manager and User roles when they are missing.</summary>
    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in Roles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Role '{role}' could not be created: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }
    }
}
