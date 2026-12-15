namespace CalendarApp.Tests.Controllers.Admin;

using System.Reflection;
using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using CalendarApp.Infrastructure.Data;
using CalendarApp.Infrastructure.Identity;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Areas.Admin.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>Admin Area UsersController over the real AdminUserService, Identity UserManager and SQLite database.</summary>
public class UsersControllerTests : IAsyncLifetime, IDisposable
{
    private const string AdminId = "admin-id";
    private const string ManagerId = "manager-id";
    private const string UserId = "user-id";

    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;

    public UsersControllerTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connection));
        services.AddIdentityCore<ApplicationUser>(o => o.Password.RequiredLength = 6)
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc)));
        _provider = services.BuildServiceProvider();

        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();
    }

    public async Task InitializeAsync()
    {
        using var scope = _provider.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles.All)
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var (id, email, first, role) in new[]
        {
            (AdminId, "admin@test.com", "Adam", Roles.Admin),
            (ManagerId, "manager@test.com", "Mia", Roles.Manager),
            (UserId, "user@test.com", "Uma", Roles.User)
        })
        {
            var user = new ApplicationUser { Id = id, UserName = email, Email = email, FirstName = first, LastName = "Test" };
            Assert.True((await userManager.CreateAsync(user, "Passw0rd!")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(user, role)).Succeeded);
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _provider.Dispose();
        _connection.Dispose();
    }

    private async Task<T> WithControllerAsync<T>(Func<UsersController, Task<T>> action, string currentUserId = AdminId)
    {
        using var scope = _provider.CreateScope();
        var controller = new UsersController(
            new AdminUserService(
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
                scope.ServiceProvider.GetRequiredService<TimeProvider>()),
            NullLogger<UsersController>.Instance);
        controller.WithUser(currentUserId, "current@test.com", Roles.Admin);
        return await action(controller);
    }

    private async Task<T> InScopeAsync<T>(Func<UserManager<ApplicationUser>, Task<T>> action)
    {
        using var scope = _provider.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>());
    }

    [Fact]
    public void Controller_IsRestrictedToAdminOnly_BeyondTheAdminOrManagerBase()
    {
        var authorize = typeof(UsersController).GetCustomAttributes<AuthorizeAttribute>(inherit: false).Single();

        Assert.Equal(Roles.Admin, authorize.Roles);
    }

    [Fact]
    public async Task Index_ListsUsersWithTheirRoles_FiltersByRoleAndSearch()
    {
        var all = await WithControllerAsync(c => c.Index(new AdminListQuery(), CancellationToken.None));
        var managers = await WithControllerAsync(c => c.Index(new AdminListQuery { Role = Roles.Manager }, CancellationToken.None));
        var searched = await WithControllerAsync(c => c.Index(new AdminListQuery { Search = "UMA" }, CancellationToken.None));

        var allModel = Assert.IsType<PagedViewModel<AdminUserListItemViewModel>>(Assert.IsType<ViewResult>(all).Model);
        Assert.Equal(3, allModel.TotalCount);
        Assert.Equal([Roles.Admin], allModel.Items.Single(u => u.Id == AdminId).Roles);
        Assert.Equal(ManagerId, Assert.Single(Assert.IsType<PagedViewModel<AdminUserListItemViewModel>>(Assert.IsType<ViewResult>(managers).Model).Items).Id);
        Assert.Equal(UserId, Assert.Single(Assert.IsType<PagedViewModel<AdminUserListItemViewModel>>(Assert.IsType<ViewResult>(searched).Model).Items).Id);
    }

    [Fact]
    public async Task Details_ShowsTheUser_UnknownIsNotFound()
    {
        var found = await WithControllerAsync(c => c.Details(UserId, CancellationToken.None));
        var missing = await WithControllerAsync(c => c.Details("nope", CancellationToken.None));

        Assert.Equal("user@test.com", Assert.IsType<AdminUserListItemViewModel>(Assert.IsType<ViewResult>(found).Model).Email);
        Assert.IsType<NotFoundResult>(missing);
    }

    [Fact]
    public async Task Create_CreatesUserWithRolesAndWorkingPassword()
    {
        var result = await WithControllerAsync(c => c.Create(new AdminUserFormViewModel
        {
            Email = "new@test.com", FirstName = "Nina", LastName = "New", Password = "Secret123!", Roles = [Roles.Manager, "Bogus", Roles.Manager]
        }, CancellationToken.None));

        Assert.Equal(nameof(UsersController.Details), Assert.IsType<RedirectToActionResult>(result).ActionName);
        await InScopeAsync(async um =>
        {
            var user = await um.FindByEmailAsync("new@test.com");
            Assert.NotNull(user);
            Assert.True(await um.CheckPasswordAsync(user, "Secret123!"));
            Assert.Equal([Roles.Manager], await um.GetRolesAsync(user));
            return true;
        });
    }

    [Fact]
    public async Task Create_WithoutRoleDefaultsToUser_WithoutPasswordOrDuplicateEmailFails()
    {
        await WithControllerAsync(c => c.Create(new AdminUserFormViewModel { Email = "plain@test.com", FirstName = "P", LastName = "L", Password = "Secret123!" }, CancellationToken.None));
        Assert.Equal([Roles.User], await InScopeAsync(async um => await um.GetRolesAsync((await um.FindByEmailAsync("plain@test.com"))!)));

        var noPassword = await WithControllerAsync(async c =>
        {
            var r = await c.Create(new AdminUserFormViewModel { Email = "x@test.com", FirstName = "X", LastName = "Y" }, CancellationToken.None);
            return (r, c.ModelState.ContainsKey(nameof(AdminUserFormViewModel.Password)));
        });
        Assert.IsType<ViewResult>(noPassword.r);
        Assert.True(noPassword.Item2);

        var duplicate = await WithControllerAsync(async c =>
        {
            var r = await c.Create(new AdminUserFormViewModel { Email = "user@test.com", FirstName = "D", LastName = "D", Password = "Secret123!" }, CancellationToken.None);
            return (r, c.ModelState[nameof(AdminUserFormViewModel.Email)]?.Errors.Count ?? 0);
        });
        Assert.IsType<ViewResult>(duplicate.r);
        Assert.True(duplicate.Item2 > 0);
        Assert.Null(await InScopeAsync(um => um.FindByEmailAsync("x@test.com")));
    }

    [Fact]
    public async Task Edit_ChangesNameEmailAndRoles_ButNeverThePasswordHash()
    {
        var hashBefore = await InScopeAsync(async um => (await um.FindByIdAsync(UserId))!.PasswordHash);

        var result = await WithControllerAsync(c => c.Edit(UserId, new AdminUserFormViewModel
        {
            Id = UserId, Email = "renamed@test.com", FirstName = "Una", LastName = "New", Roles = [Roles.Manager, Roles.User], Password = "Hacked123!"
        }, CancellationToken.None));

        Assert.IsType<RedirectToActionResult>(result);
        await InScopeAsync(async um =>
        {
            var user = (await um.FindByIdAsync(UserId))!;
            Assert.Equal(("renamed@test.com", "renamed@test.com", "Una", "New"), (user.Email, user.UserName, user.FirstName, user.LastName));
            Assert.Equal([Roles.Manager, Roles.User], (await um.GetRolesAsync(user)).Order());
            Assert.Equal(hashBefore, user.PasswordHash);
            Assert.True(await um.CheckPasswordAsync(user, "Passw0rd!"));
            return true;
        });
    }

    [Fact]
    public async Task Edit_MismatchedIdIsBadRequest_UnknownIsNotFound_NoRoleIsInvalid()
    {
        var form = new AdminUserFormViewModel { Id = UserId, Email = "user@test.com", FirstName = "U", LastName = "T", Roles = [Roles.User] };

        Assert.IsType<BadRequestResult>(await WithControllerAsync(c => c.Edit("other", form, CancellationToken.None)));
        Assert.IsType<NotFoundResult>(await WithControllerAsync(c => c.Edit("nope", new AdminUserFormViewModel { Id = "nope", Roles = [Roles.User] }, CancellationToken.None)));

        form.Roles = [];
        var invalid = await WithControllerAsync(async c => (await c.Edit(UserId, form, CancellationToken.None), c.ModelState.IsValid));
        Assert.IsType<ViewResult>(invalid.Item1);
        Assert.False(invalid.Item2);
    }

    [Fact]
    public async Task Edit_CannotRemoveOwnAdminRole_NorDemoteTheLastAdmin()
    {
        var self = await WithControllerAsync(c => c.Edit(AdminId,
            new AdminUserFormViewModel { Id = AdminId, Email = "admin@test.com", FirstName = "A", LastName = "T", Roles = [Roles.User] }, CancellationToken.None));
        Assert.IsType<ViewResult>(self);

        var lastAdmin = await WithControllerAsync(c => c.Edit(AdminId,
            new AdminUserFormViewModel { Id = AdminId, Email = "admin@test.com", FirstName = "A", LastName = "T", Roles = [Roles.User] }, CancellationToken.None), currentUserId: ManagerId);
        Assert.IsType<ViewResult>(lastAdmin);

        Assert.Equal([Roles.Admin], await InScopeAsync(async um => await um.GetRolesAsync((await um.FindByIdAsync(AdminId))!)));
    }

    [Fact]
    public async Task DeleteConfirmed_RemovesTheUser_ButNotOneselfNorTheLastAdmin()
    {
        Assert.IsType<RedirectToActionResult>(await WithControllerAsync(c => c.DeleteConfirmed(UserId, CancellationToken.None)));
        Assert.Null(await InScopeAsync(um => um.FindByIdAsync(UserId)));
        Assert.IsType<NotFoundResult>(await WithControllerAsync(c => c.DeleteConfirmed(UserId, CancellationToken.None)));

        var self = await WithControllerAsync(c => c.DeleteConfirmed(AdminId, CancellationToken.None));
        var lastAdmin = await WithControllerAsync(c => c.DeleteConfirmed(AdminId, CancellationToken.None), currentUserId: ManagerId);

        Assert.IsType<ViewResult>(self);
        Assert.Equal("Delete", ((ViewResult)lastAdmin).ViewName);
        Assert.NotNull(await InScopeAsync(um => um.FindByIdAsync(AdminId)));
    }

    [Fact]
    public async Task DeleteConfirmed_RemovesTheUsersNotificationsInvitationsAndReceivedShares_KeepsOthers()
    {
        using (var scope = _provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var now = new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);
            db.Calendars.AddRange(
                new CalendarApp.Domain.Entities.Calendar { Id = 1, Name = "Admin", Color = "#111111", OwnerId = AdminId },
                new CalendarApp.Domain.Entities.Calendar { Id = 2, Name = "Uma", Color = "#222222", OwnerId = UserId });
            db.Events.Add(new CalendarApp.Domain.Entities.Event { Id = 1, CalendarId = 1, Title = "E", StartDate = now, EndDate = now.AddHours(1), CreatedAt = now, UpdatedAt = now });
            db.CalendarShares.AddRange(
                new CalendarApp.Domain.Entities.CalendarShare { Id = 1, CalendarId = 1, SharedWithUserId = UserId, SharedAt = now },
                new CalendarApp.Domain.Entities.CalendarShare { Id = 2, CalendarId = 2, SharedWithUserId = ManagerId, SharedAt = now });
            db.Invitations.AddRange(
                new CalendarApp.Domain.Entities.Invitation { Id = 1, EventId = 1, InvitedUserId = UserId, InvitedByUserId = AdminId, SentAt = now },
                new CalendarApp.Domain.Entities.Invitation { Id = 2, EventId = 1, InvitedUserId = ManagerId, InvitedByUserId = AdminId, SentAt = now });
            db.Notifications.AddRange(
                new CalendarApp.Domain.Entities.Notification { Id = 1, UserId = UserId, Message = "a", CreatedAt = now },
                new CalendarApp.Domain.Entities.Notification { Id = 2, UserId = ManagerId, Message = "b", CreatedAt = now });
            await db.SaveChangesAsync();
        }

        Assert.IsType<RedirectToActionResult>(await WithControllerAsync(c => c.DeleteConfirmed(UserId, CancellationToken.None)));

        using var check = _provider.CreateScope();
        var context = check.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal([1], await context.Calendars.Select(c => c.Id).ToListAsync());
        Assert.Equal([2], await context.Invitations.Select(i => i.Id).ToListAsync());
        Assert.Equal([2], await context.Notifications.Select(n => n.Id).ToListAsync());
        Assert.Empty(await context.CalendarShares.ToListAsync());
    }
}
