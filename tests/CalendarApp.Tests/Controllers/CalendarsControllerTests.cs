namespace CalendarApp.Tests.Controllers;

using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

/// <summary>CalendarsController over the real CalendarService, Unit of Work and SQL Server database.</summary>
public class CalendarsControllerTests : ServiceTestBase
{
    private (CalendarsController Controller, IDisposable Context) CreateController(string userId = AliceId)
    {
        var context = Database.CreateContext();
        var unitOfWork = new ApplicationUnitOfWork(context);
        var users = new FakeUserService(context);
        var controller = new CalendarsController(
            new CalendarService(unitOfWork, users, Clock),
            new CalendarShareService(unitOfWork, users, Clock),
            NullLogger<CalendarsController>.Instance);

        controller.WithUser(userId, $"{userId}@test.com");
        return (controller, context);
    }

    private Task ArrangeDataAsync(ShareAccessLevel level = ShareAccessLevel.ReadWrite, bool accepted = true) => ArrangeAsync(db =>
    {
        db.Calendars.AddRange(
            new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId },
            new Calendar { Id = 2, Name = "Bob", Color = "#222222", OwnerId = BobId },
            new Calendar { Id = 3, Name = "Carol", Color = "#333333", OwnerId = CarolId });
        db.CalendarShares.Add(new CalendarShare { CalendarId = 2, SharedWithUserId = AliceId, AccessLevel = level, IsAccepted = accepted });
    });

    [Fact]
    public async Task Index_ShowsOwnAndAcceptedSharedCalendars_ButNotPendingOrForeign()
    {
        await ArrangeDataAsync();
        await ArrangeAsync(db => db.CalendarShares.Add(new CalendarShare { CalendarId = 3, SharedWithUserId = AliceId, AccessLevel = ShareAccessLevel.ReadOnly, IsAccepted = false }));
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Index(CancellationToken.None);

        var model = Assert.IsType<CalendarIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(["Alice", "Bob"], model.Calendars.Select(c => c.Name).Order());
        Assert.Equal("Carol", Assert.Single(model.PendingShares).CalendarName);

        // Only a calendar shared with the user carries a share id (used by the "leave" button).
        Assert.Null(model.Calendars.Single(c => c.Name == "Alice").ShareId);
        Assert.NotNull(model.Calendars.Single(c => c.Name == "Bob").ShareId);
    }

    [Fact]
    public async Task Create_Valid_SavesOwnedCalendarAndRedirectsToDetails()
    {
        var (controller, context) = CreateController();
        int id;
        using (context)
        {
            var result = await controller.Create(new CalendarFormViewModel { Name = "School", Color = "#abcdef" }, CancellationToken.None);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(nameof(CalendarsController.Details), redirect.ActionName);
            id = Assert.IsType<int>(redirect.RouteValues!["id"]);
        }

        Assert.Equal(AliceId, await QueryAsync(db => db.Calendars.Where(c => c.Id == id).Select(c => c.OwnerId).SingleAsync()));
    }

    [Fact]
    public async Task Create_InvalidModelState_ReturnsViewWithoutSaving()
    {
        var (controller, context) = CreateController();
        using var _ = context;
        controller.ModelState.AddModelError(nameof(CalendarFormViewModel.Name), "The name is required.");

        Assert.IsType<ViewResult>(await controller.Create(new CalendarFormViewModel { Color = "#abcdef" }, CancellationToken.None));
        Assert.False(await QueryAsync(db => db.Calendars.AnyAsync()));
    }

    [Fact]
    public async Task Details_Foreign_Forbids_Unknown_NotFound()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        Assert.IsType<ViewResult>(await controller.Details(1, CancellationToken.None));
        Assert.IsType<ForbidResult>(await controller.Details(3, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.Details(99, CancellationToken.None));
    }

    [Fact]
    public async Task Edit_WithoutManageAccess_Forbids()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadWrite);
        var (controller, context) = CreateController();
        using var _ = context;

        Assert.IsType<ForbidResult>(await controller.Edit(2, CancellationToken.None));
        Assert.IsType<ForbidResult>(await controller.Edit(2, new CalendarFormViewModel { Id = 2, Name = "Hack", Color = "#000000" }, CancellationToken.None));
        Assert.Equal("Bob", await QueryAsync(db => db.Calendars.Where(c => c.Id == 2).Select(c => c.Name).SingleAsync()));
    }

    [Fact]
    public async Task Edit_Owner_UpdatesCalendar_AndMismatchedIdIsBadRequest()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            Assert.IsType<BadRequestResult>(await controller.Edit(1, new CalendarFormViewModel { Id = 3, Name = "X", Color = "#000000" }, CancellationToken.None));
            Assert.IsType<RedirectToActionResult>(await controller.Edit(1, new CalendarFormViewModel { Id = 1, Name = "Hideout", Color = "#00ff00" }, CancellationToken.None));
        }

        Assert.Equal(("Hideout", "#00ff00"), await QueryAsync(async db =>
        {
            var c = await db.Calendars.SingleAsync(c => c.Id == 1);
            return (c.Name, c.Color);
        }));
    }

    [Fact]
    public async Task Delete_OnlyOwnerMayDelete()
    {
        await ArrangeDataAsync(ShareAccessLevel.Manage);
        var (controller, context) = CreateController();
        using (context)
        {
            // Manage access on Bob's calendar is not enough to delete it.
            Assert.IsType<ForbidResult>(await controller.Delete(2, CancellationToken.None));
            Assert.IsType<ForbidResult>(await controller.DeleteConfirmed(2, CancellationToken.None));

            Assert.IsType<ViewResult>(await controller.Delete(1, CancellationToken.None));
            Assert.Equal(nameof(CalendarsController.Index), Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(1, CancellationToken.None)).ActionName);
        }

        Assert.True(await QueryAsync(db => db.Calendars.AnyAsync(c => c.Id == 2)));
        Assert.False(await QueryAsync(db => db.Calendars.AnyAsync(c => c.Id == 1)));
    }
}
