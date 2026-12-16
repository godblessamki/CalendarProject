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

/// <summary>Admin Area NotificationsController and DashboardController over the real admin services and SQL Server database.</summary>
public class NotificationsControllerTests : ServiceTestBase
{
    private (NotificationsController Controller, IDisposable Context) CreateController()
    {
        var context = Database.CreateContext();
        var controller = new NotificationsController(
            new AdminNotificationService(new ApplicationUnitOfWork(context), new FakeUserService(context), Clock),
            NullLogger<NotificationsController>.Instance);

        controller.WithUser(BobId, "bob@test.com", Roles.Manager);
        return (controller, context);
    }

    private Task ArrangeDataAsync() => ArrangeAsync(db => db.Notifications.AddRange(
        new Notification { Id = 1, UserId = AliceId, Type = NotificationType.System, Message = "Vitajte", CreatedAt = Now.AddHours(-2) },
        new Notification { Id = 2, UserId = CarolId, Type = NotificationType.System, Message = "Maintenance", CreatedAt = Now.AddHours(-1), IsRead = true }));

    [Fact]
    public async Task Index_ListsAllUsersNotificationsAndKeepsTheQueryForTheFilters()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;
        var query = new AdminListQuery { IsRead = false };

        var result = await controller.Index(query, CancellationToken.None);

        var model = Assert.IsType<PagedViewModel<AdminNotificationViewModel>>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(1, Assert.Single(model.Items).Id);
        Assert.Same(query, controller.ViewBag.Query);
    }

    [Fact]
    public async Task Create_SavesForTheUserAndRedirectsToDetails_UnknownUserShowsFieldError()
    {
        var (controller, context) = CreateController();
        using (context)
        {
            var unknown = await controller.Create(new AdminNotificationFormViewModel { UserEmail = "nobody@test.com", Message = "X" }, CancellationToken.None);
            Assert.IsType<ViewResult>(unknown);
            Assert.NotEmpty(controller.ModelState[nameof(AdminNotificationFormViewModel.UserEmail)]!.Errors);
            controller.ModelState.Clear();

            var result = await controller.Create(new AdminNotificationFormViewModel { UserEmail = "alice@test.com", Message = "Hey" }, CancellationToken.None);
            Assert.Equal(nameof(NotificationsController.Details), Assert.IsType<RedirectToActionResult>(result).ActionName);
        }

        var notification = await QueryAsync(db => db.Notifications.SingleAsync());
        Assert.Equal((AliceId, "Hey"), (notification.UserId, notification.Message));
    }

    [Fact]
    public async Task Edit_MismatchedIdIsBadRequest_ValidUpdatesAndMarksRead()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            var form = new AdminNotificationFormViewModel { Id = 1, UserEmail = "alice@test.com", Message = "Changed", Type = NotificationType.System, IsRead = true };

            Assert.IsType<BadRequestResult>(await controller.Edit(2, form, CancellationToken.None));
            Assert.IsType<RedirectToActionResult>(await controller.Edit(1, form, CancellationToken.None));
        }

        var notification = await QueryAsync(db => db.Notifications.SingleAsync(n => n.Id == 1));
        Assert.Equal(("Changed", true), (notification.Message, notification.IsRead));
    }

    [Fact]
    public async Task DeleteConfirmed_RemovesTheNotification_UnknownIsNotFound()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(1, CancellationToken.None));
            Assert.IsType<NotFoundResult>(await controller.DeleteConfirmed(1, CancellationToken.None));
        }

        Assert.Equal(1, await QueryAsync(db => db.Notifications.CountAsync()));
    }

    [Fact]
    public async Task Dashboard_ShowsStatistics()
    {
        await ArrangeDataAsync();
        var context = Database.CreateContext();
        using var _ = context;
        var dashboard = new DashboardController(new AdminStatisticsService(new ApplicationUnitOfWork(context), new FakeUserService(context), Clock));

        var result = await dashboard.Index(CancellationToken.None);

        var model = Assert.IsType<AdminDashboardViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal((3, 1), (model.UserCount, model.UnreadNotificationCount));
    }
}
