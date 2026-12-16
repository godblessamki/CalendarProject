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

/// <summary>SharesController over the real CalendarShareService, Unit of Work and SQL Server database.</summary>
public class SharesControllerTests : ServiceTestBase
{
    private (SharesController Controller, IDisposable Context) CreateController(string userId)
    {
        var context = Database.CreateContext();
        var controller = new SharesController(
            new CalendarShareService(new ApplicationUnitOfWork(context), new FakeUserService(context), Clock),
            NullLogger<SharesController>.Instance);

        controller.WithUser(userId, $"{userId}@test.com");
        return (controller, context);
    }

    /// <summary>Alice owns calendar 1; share 5 gives Bob access to it at the given level.</summary>
    private Task ArrangeDataAsync(ShareAccessLevel? bobLevel = null, bool accepted = true) => ArrangeAsync(db =>
    {
        db.Calendars.Add(new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId });
        if (bobLevel is ShareAccessLevel level)
        {
            db.CalendarShares.Add(new CalendarShare { Id = 5, CalendarId = 1, SharedWithUserId = BobId, AccessLevel = level, IsAccepted = accepted, SharedAt = Now });
        }
    });

    // --- Create ---

    [Fact]
    public async Task Create_Get_OwnerMayGrantManage_NonManagerForbidden()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadWrite);
        var (owner, ownerContext) = CreateController(AliceId);
        var (bob, bobContext) = CreateController(BobId);
        using var _ = ownerContext;
        using var __ = bobContext;

        var form = Assert.IsType<ShareCalendarViewModel>(Assert.IsType<ViewResult>(await owner.Create(1, CancellationToken.None)).Model);
        Assert.True(form.CanGrantManage);
        Assert.IsType<ForbidResult>(await bob.Create(1, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await owner.Create(99, CancellationToken.None));
    }

    [Fact]
    public async Task Create_Valid_SavesPendingShareAndNotifiesRecipient()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController(AliceId);
        using (context)
        {
            var result = await controller.Create(new ShareCalendarViewModel { CalendarId = 1, Email = "bob@test.com", AccessLevel = ShareAccessLevel.ReadWrite }, CancellationToken.None);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(("Details", "Calendars"), (redirect.ActionName, redirect.ControllerName));
        }

        var share = await QueryAsync(db => db.CalendarShares.SingleAsync());
        Assert.Equal((BobId, ShareAccessLevel.ReadWrite, false), (share.SharedWithUserId, share.AccessLevel, share.IsAccepted));
        Assert.Equal(NotificationType.CalendarShared, await QueryAsync(db => db.Notifications.Where(n => n.UserId == BobId).Select(n => n.Type).SingleAsync()));
    }

    [Fact]
    public async Task Create_UnknownEmail_ReturnsViewWithFieldErrorAndRefilledForm()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController(AliceId);
        using var _ = context;
        var model = new ShareCalendarViewModel { CalendarId = 1, Email = "nobody@test.com" };

        var result = await controller.Create(model, CancellationToken.None);

        Assert.Same(model, Assert.IsType<ViewResult>(result).Model);
        Assert.NotEmpty(controller.ModelState[nameof(ShareCalendarViewModel.Email)]!.Errors);
        Assert.Equal("Alice", model.CalendarName);
        Assert.True(model.CanGrantManage);
        Assert.False(await QueryAsync(db => db.CalendarShares.AnyAsync()));
    }

    [Fact]
    public async Task Create_ManageLevelByNonOwner_Forbids()
    {
        await ArrangeDataAsync(ShareAccessLevel.Manage);
        var (controller, context) = CreateController(BobId);
        using var _ = context;

        var result = await controller.Create(new ShareCalendarViewModel { CalendarId = 1, Email = "carol@test.com", AccessLevel = ShareAccessLevel.Manage }, CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
        Assert.Equal(1, await QueryAsync(db => db.CalendarShares.CountAsync()));
    }

    // --- Accept / Decline ---

    [Fact]
    public async Task Accept_Recipient_AcceptsAndRedirectsToCalendars_OthersForbidden()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadOnly, accepted: false);
        var (carol, carolContext) = CreateController(CarolId);
        var (bob, bobContext) = CreateController(BobId);
        using var _ = carolContext;
        using var __ = bobContext;

        Assert.IsType<ForbidResult>(await carol.Accept(5, CancellationToken.None));
        Assert.False(await QueryAsync(db => db.CalendarShares.Where(s => s.Id == 5).Select(s => s.IsAccepted).SingleAsync()));

        var result = await bob.Accept(5, CancellationToken.None);

        Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(result).ActionName);
        Assert.True(await QueryAsync(db => db.CalendarShares.Where(s => s.Id == 5).Select(s => s.IsAccepted).SingleAsync()));
    }

    [Fact]
    public async Task Decline_Recipient_RemovesShare()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadOnly, accepted: false);
        var (controller, context) = CreateController(BobId);
        using (context)
        {
            Assert.IsType<RedirectToActionResult>(await controller.Decline(5, CancellationToken.None));
            Assert.IsType<NotFoundResult>(await controller.Decline(5, CancellationToken.None));
        }

        Assert.False(await QueryAsync(db => db.CalendarShares.AnyAsync()));
    }

    // --- UpdateAccessLevel / Revoke ---

    [Fact]
    public async Task UpdateAccessLevel_Owner_ChangesLevel_RedirectsToCalendar()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadOnly);
        var (controller, context) = CreateController(AliceId);
        using (context)
        {
            var result = await controller.UpdateAccessLevel(5, 1, ShareAccessLevel.Manage, CancellationToken.None);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(("Details", "Calendars"), (redirect.ActionName, redirect.ControllerName));
        }

        Assert.Equal(ShareAccessLevel.Manage, await QueryAsync(db => db.CalendarShares.Where(s => s.Id == 5).Select(s => s.AccessLevel).SingleAsync()));
    }

    [Fact]
    public async Task UpdateAccessLevel_ByRecipientWithoutManage_Forbids()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadWrite);
        var (controller, context) = CreateController(BobId);
        using var _ = context;

        Assert.IsType<ForbidResult>(await controller.UpdateAccessLevel(5, 1, ShareAccessLevel.Manage, CancellationToken.None));
        Assert.Equal(ShareAccessLevel.ReadWrite, await QueryAsync(db => db.CalendarShares.Where(s => s.Id == 5).Select(s => s.AccessLevel).SingleAsync()));
    }

    [Fact]
    public async Task Revoke_Leaving_RedirectsToCalendarList()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadWrite);
        var (controller, context) = CreateController(BobId);
        using (context)
        {
            var result = await controller.Revoke(5, 1, leaving: true, CancellationToken.None);

            Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(result).ActionName);
        }

        Assert.False(await QueryAsync(db => db.CalendarShares.AnyAsync()));
    }

    [Fact]
    public async Task Revoke_ByOwner_RedirectsToCalendarDetail_AndOutsiderIsForbidden()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadWrite);
        var (outsider, outsiderContext) = CreateController(CarolId);
        var (owner, ownerContext) = CreateController(AliceId);
        using var _ = outsiderContext;
        using var __ = ownerContext;

        Assert.IsType<ForbidResult>(await outsider.Revoke(5, 1, leaving: false, CancellationToken.None));
        Assert.True(await QueryAsync(db => db.CalendarShares.AnyAsync()));

        var redirect = Assert.IsType<RedirectToActionResult>(await owner.Revoke(5, 1, leaving: false, CancellationToken.None));

        Assert.Equal(("Details", 1), (redirect.ActionName, redirect.RouteValues!["id"]));
        Assert.False(await QueryAsync(db => db.CalendarShares.AnyAsync()));
    }
}
