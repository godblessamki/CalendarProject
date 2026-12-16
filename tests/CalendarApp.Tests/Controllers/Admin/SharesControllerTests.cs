namespace CalendarApp.Tests.Controllers.Admin;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Areas.Admin.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

/// <summary>Admin Area SharesController over the real AdminShareService, Unit of Work and SQL Server database.</summary>
public class SharesControllerTests : ServiceTestBase
{
    private (SharesController Controller, IDisposable Context) CreateController()
    {
        var context = Database.CreateContext();
        var controller = new SharesController(
            new AdminShareService(new ApplicationUnitOfWork(context), new FakeUserService(context), Clock),
            NullLogger<SharesController>.Instance);

        controller.WithUser(BobId, "bob@test.com", Roles.Manager);
        return (controller, context);
    }

    private Task ArrangeDataAsync() => ArrangeAsync(db =>
    {
        db.Calendars.AddRange(
            new Calendar { Id = 1, Name = "Hideout", Color = "#111111", OwnerId = AliceId },
            new Calendar { Id = 2, Name = "Crew", Color = "#222222", OwnerId = BobId });
        db.CalendarShares.AddRange(
            new CalendarShare { Id = 1, CalendarId = 1, SharedWithUserId = BobId, AccessLevel = ShareAccessLevel.ReadOnly, SharedAt = Now.AddHours(-2), IsAccepted = true },
            new CalendarShare { Id = 2, CalendarId = 2, SharedWithUserId = CarolId, AccessLevel = ShareAccessLevel.ReadWrite, SharedAt = Now.AddHours(-1) });
    });

    [Fact]
    public async Task Index_ListsSharesOfAllUsers_FiltersByAcceptedStateAndCalendar()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var all = Assert.IsType<PagedViewModel<AdminShareViewModel>>(Assert.IsType<ViewResult>(await controller.Index(new AdminListQuery(), CancellationToken.None)).Model);
        var pending = Assert.IsType<PagedViewModel<AdminShareViewModel>>(Assert.IsType<ViewResult>(await controller.Index(new AdminListQuery { IsAccepted = false }, CancellationToken.None)).Model);
        var ofCalendar = Assert.IsType<PagedViewModel<AdminShareViewModel>>(Assert.IsType<ViewResult>(await controller.Index(new AdminListQuery { CalendarId = 1 }, CancellationToken.None)).Model);
        var searched = Assert.IsType<PagedViewModel<AdminShareViewModel>>(Assert.IsType<ViewResult>(await controller.Index(new AdminListQuery { Search = "crew" }, CancellationToken.None)).Model);

        Assert.Equal(2, all.TotalCount);
        Assert.Equal(2, Assert.Single(pending.Items).Id);
        Assert.Equal("bob@test.com", Assert.Single(ofCalendar.Items).UserEmail);
        Assert.Equal(2, Assert.Single(searched.Items).Id);
        Assert.Equal(2, ((IReadOnlyList<CalendarApp.Application.DTOs.LookupItemDto>)controller.ViewBag.Calendars).Count);
    }

    [Fact]
    public async Task Details_ShowsTheShare_UnknownIsNotFound()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var model = Assert.IsType<AdminShareViewModel>(Assert.IsType<ViewResult>(await controller.Details(1, CancellationToken.None)).Model);

        Assert.Equal(("Hideout", "bob@test.com"), (model.CalendarName, model.UserEmail));
        Assert.IsType<NotFoundResult>(await controller.Details(99, CancellationToken.None));
    }

    [Fact]
    public async Task Create_SavesShareAndNotifiesTheRecipient()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            var result = await controller.Create(
                new AdminShareFormViewModel { CalendarId = 1, UserEmail = "carol@test.com", AccessLevel = ShareAccessLevel.Manage }, CancellationToken.None);

            Assert.Equal(nameof(SharesController.Details), Assert.IsType<RedirectToActionResult>(result).ActionName);
        }

        var share = await QueryAsync(db => db.CalendarShares.SingleAsync(s => s.CalendarId == 1 && s.SharedWithUserId == CarolId));
        Assert.Equal((ShareAccessLevel.Manage, false), (share.AccessLevel, share.IsAccepted));
        var notification = await QueryAsync(db => db.Notifications.SingleAsync());
        Assert.Equal((CarolId, NotificationType.CalendarShared), (notification.UserId, notification.Type));
    }

    [Fact]
    public async Task Create_RejectsUnknownUserOwnerAndDuplicate_ReturningTheFormWithOptions()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        foreach (var email in new[] { "nobody@test.com", "alice@test.com", "bob@test.com" })
        {
            controller.ModelState.Clear();
            var result = await controller.Create(new AdminShareFormViewModel { CalendarId = 1, UserEmail = email }, CancellationToken.None);

            var model = Assert.IsType<AdminShareFormViewModel>(Assert.IsType<ViewResult>(result).Model);
            Assert.NotEmpty(controller.ModelState[nameof(AdminShareFormViewModel.UserEmail)]!.Errors);
            Assert.Equal(2, model.AvailableCalendars.Count);
        }

        controller.ModelState.Clear();
        Assert.IsType<ViewResult>(await controller.Create(new AdminShareFormViewModel { CalendarId = 99, UserEmail = "carol@test.com" }, CancellationToken.None));
        Assert.NotEmpty(controller.ModelState[nameof(AdminShareFormViewModel.CalendarId)]!.Errors);
        Assert.Equal(2, await QueryAsync(db => db.CalendarShares.CountAsync()));
    }

    [Fact]
    public async Task Edit_ChangesAccessLevelAndAcceptedState_MismatchedIdIsBadRequest()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            var form = new AdminShareFormViewModel { Id = 2, CalendarId = 2, UserEmail = "carol@test.com", AccessLevel = ShareAccessLevel.Manage, IsAccepted = true };

            Assert.IsType<BadRequestResult>(await controller.Edit(1, form, CancellationToken.None));
            Assert.IsType<RedirectToActionResult>(await controller.Edit(2, form, CancellationToken.None));
        }

        var share = await QueryAsync(db => db.CalendarShares.SingleAsync(s => s.Id == 2));
        Assert.Equal((ShareAccessLevel.Manage, true, CarolId), (share.AccessLevel, share.IsAccepted, share.SharedWithUserId));
    }

    [Fact]
    public async Task DeleteConfirmed_RemovesTheShare_UnknownIsNotFound()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(1, CancellationToken.None));
            Assert.IsType<NotFoundResult>(await controller.DeleteConfirmed(1, CancellationToken.None));
        }

        Assert.Equal(2, (await QueryAsync(db => db.CalendarShares.SingleAsync())).Id);
    }
}
