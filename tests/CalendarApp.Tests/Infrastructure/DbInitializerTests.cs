namespace CalendarApp.Tests.Infrastructure;

using CalendarApp.Application.Common;
using CalendarApp.Domain.Enums;
using CalendarApp.Infrastructure.Data;
using CalendarApp.Infrastructure.Data.Seeding;
using CalendarApp.Infrastructure.Identity;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Application.Services.Implementations;
using CalendarApp.Tests.TestHelpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public class DbInitializerTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DatabaseInitializationOptions SeedAll = new() { ApplyMigrations = false, SeedDemoData = true };

    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;

    public DbInitializerTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connection));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(Now));
        _provider = services.BuildServiceProvider();

        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();
    }

    public void Dispose()
    {
        _provider.Dispose();
        _connection.Dispose();
    }

    private async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        using var scope = _provider.CreateScope();
        return await action(scope.ServiceProvider);
    }

    [Fact]
    public async Task InitializeAsync_CreatesRolesAndDemoAccountsWithTheirPasswords()
    {
        await DbInitializer.InitializeAsync(_provider, SeedAll);

        await InScopeAsync(async sp =>
        {
            var roles = sp.GetRequiredService<RoleManager<IdentityRole>>().Roles.Select(r => r.Name).ToList();
            Assert.Equal(Roles.All.Order(), roles.Order());

            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
            foreach (var (email, password, role) in new[]
            {
                (DemoData.AdminEmail, DemoData.AdminPassword, Roles.Admin),
                (DemoData.ManagerEmail, DemoData.ManagerPassword, Roles.Manager),
                (DemoData.UserEmail, DemoData.UserPassword, Roles.User)
            })
            {
                var user = await userManager.FindByEmailAsync(email);
                Assert.NotNull(user);
                Assert.True(user.EmailConfirmed);
                Assert.True(await userManager.CheckPasswordAsync(user, password), email);
                Assert.Equal([role], await userManager.GetRolesAsync(user));
            }

            return true;
        });
    }

    [Fact]
    public async Task InitializeAsync_SeedsCategoriesAndDemoContent()
    {
        await DbInitializer.InitializeAsync(_provider, SeedAll);

        await InScopeAsync(async sp =>
        {
            var db = sp.GetRequiredService<ApplicationDbContext>();
            var userId = (await db.Users.SingleAsync(u => u.Email == DemoData.UserEmail)).Id;
            var managerId = (await db.Users.SingleAsync(u => u.Email == DemoData.ManagerEmail)).Id;

            var categories = await db.Categories.ToListAsync();
            Assert.Equal(6, categories.Count);
            Assert.All(categories, c => Assert.StartsWith("bi-", c.Icon));

            Assert.Equal(["Heists", "Hideout"], await db.Calendars.Where(c => c.OwnerId == userId).Select(c => c.Name).OrderBy(n => n).ToListAsync());
            Assert.Equal(2, await db.Calendars.CountAsync(c => c.OwnerId == managerId));
            Assert.Equal(12, await db.Events.CountAsync());
            Assert.True(await db.Events.AnyAsync(e => e.Recurrence == RecurrenceType.Weekly));
            Assert.True(await db.Events.AnyAsync(e => e.IsAllDay));
            Assert.All(await db.Events.Where(e => e.IsAllDay).ToListAsync(), e =>
            {
                Assert.Equal(TimeSpan.Zero, e.StartDate.TimeOfDay);
                Assert.Equal(TimeSpan.Zero, e.EndDate.TimeOfDay);
            });

            var shares = await db.CalendarShares.Include(s => s.Calendar).OrderBy(s => s.Calendar.Name).ToListAsync();
            Assert.Collection(shares,
                team =>
                {
                    Assert.True(team.IsAccepted);
                    Assert.Equal(ShareAccessLevel.ReadWrite, team.AccessLevel);
                },
                company => Assert.False(company.IsAccepted));

            var invitation = await db.Invitations.Include(i => i.Event).SingleAsync();
            Assert.Equal((userId, managerId, InvitationStatus.Pending), (invitation.InvitedUserId, invitation.InvitedByUserId, invitation.Status));
            Assert.Equal("Heist with Raul", invitation.Event.Title);

            Assert.Equal(4, await db.Notifications.CountAsync(n => n.UserId == userId));
            Assert.Equal(2, await db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead));
            return true;
        });
    }

    [Fact]
    public async Task DemoContent_IsVisibleThroughServicesForTheDemoUser()
    {
        await DbInitializer.InitializeAsync(_provider, SeedAll);

        var occurrences = await InScopeAsync(async sp =>
        {
            var db = sp.GetRequiredService<ApplicationDbContext>();
            var userId = (await db.Users.SingleAsync(u => u.Email == DemoData.UserEmail)).Id;
            var clock = sp.GetRequiredService<TimeProvider>();
            var events = new EventService(new ApplicationUnitOfWork(db), new FakeUserService(db), clock);
            return await events.GetOccurrencesAsync(userId, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31, 23, 59, 59));
        });

        var titles = occurrences.Select(o => o.Title).ToHashSet();
        Assert.Contains("Crew Briefing", titles);      // own weekly event
        Assert.Contains("Getaway Route Planning", titles); // accepted share
        Assert.DoesNotContain("Pool Party on Starfish Island", titles); // share not accepted yet
        Assert.True(occurrences.Count(o => o.Title == "Crew Briefing") >= 4);
    }

    [Fact]
    public async Task InitializeAsync_RunTwice_DoesNotDuplicateAnything()
    {
        await DbInitializer.InitializeAsync(_provider, SeedAll);
        await DbInitializer.InitializeAsync(_provider, SeedAll);

        var counts = await InScopeAsync(async sp =>
        {
            var db = sp.GetRequiredService<ApplicationDbContext>();
            return (await db.Roles.CountAsync(), await db.Users.CountAsync(), await db.Categories.CountAsync(),
                await db.Calendars.CountAsync(), await db.Events.CountAsync(), await db.Notifications.CountAsync());
        });

        Assert.Equal((3, 3, 6, 4, 12, 4), counts);
    }

    [Fact]
    public async Task InitializeAsync_WithoutDemoData_CreatesOnlyRoles()
    {
        await DbInitializer.InitializeAsync(_provider, new DatabaseInitializationOptions { ApplyMigrations = false, SeedDemoData = false });

        var counts = await InScopeAsync(async sp =>
        {
            var db = sp.GetRequiredService<ApplicationDbContext>();
            return (await db.Roles.CountAsync(), await db.Users.CountAsync(), await db.Categories.CountAsync());
        });

        Assert.Equal((3, 0, 0), counts);
    }
}
