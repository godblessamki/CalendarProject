namespace CalendarApp.Tests.Controllers;

using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using System.Security.Claims;
using CalendarApp.Infrastructure.Data;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Controllers;
using CalendarApp.Web.ViewComponents;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

/// <summary>NotificationsController and the navbar bell over the real NotificationService and SQL Server database.</summary>
public class NotificationsControllerTests : ServiceTestBase
{
    private (NotificationsController Controller, IDisposable Context) CreateController(string userId = AliceId)
    {
        var context = Database.CreateContext();
        var controller = new NotificationsController(
            new NotificationService(new ApplicationUnitOfWork(context), Clock),
            NullLogger<NotificationsController>.Instance);

        controller.WithUser(userId, $"{userId}@test.com");
        return (controller, context);
    }

    /// <summary>Alice has: 1 invitation about event 10, 2 a calendar share, 3 a system message, 4 an already read one, 5 a reminder that is not due yet. Bob has 6.</summary>
    private Task ArrangeDataAsync() => ArrangeAsync(db =>
    {
        db.Calendars.Add(new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId });
        db.Events.Add(new Event { Id = 10, Title = "Dinner", CalendarId = 1, StartDate = Now.AddDays(5), EndDate = Now.AddDays(5).AddHours(2) });
        db.Notifications.AddRange(
            Notification(1, AliceId, NotificationType.EventInvitation, 5, eventId: 10),
            Notification(2, AliceId, NotificationType.CalendarShared, 4),
            Notification(3, AliceId, NotificationType.System, 3),
            Notification(4, AliceId, NotificationType.System, 2, isRead: true),
            Notification(5, AliceId, NotificationType.EventReminder, 1, eventId: 10, remindAt: Now.AddDays(4)),
            Notification(6, BobId, NotificationType.System, 1));
    });

    private static Notification Notification(int id, string userId, NotificationType type, int hoursAgo, int? eventId = null, bool isRead = false, DateTime? remindAt = null) => new()
    {
        Id = id, UserId = userId, Type = type, Message = $"Message {id}", CreatedAt = Now.AddHours(-hoursAgo), EventId = eventId, IsRead = isRead, RemindAt = remindAt
    };

    [Fact]
    public async Task Index_ListsOwnVisibleNotificationsNewestFirst()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Index(CancellationToken.None);

        var model = Assert.IsAssignableFrom<IReadOnlyList<NotificationViewModel>>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal([4, 3, 2, 1], model.Select(n => n.Id)); // not Bob's, not the reminder that is not due yet
    }

    [Fact]
    public async Task Open_MarksAsReadAndRedirectsToTheEvent()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            var result = await controller.Open(1, CancellationToken.None);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(("Details", "Events", 10), (redirect.ActionName, redirect.ControllerName, redirect.RouteValues!["id"]));
        }

        var notification = await QueryAsync(db => db.Notifications.SingleAsync(n => n.Id == 1));
        Assert.True(notification.IsRead);
        Assert.Equal(Now, notification.ReadAt);
    }

    [Fact]
    public async Task Open_CalendarShareGoesToCalendars_OtherTypesBackToList()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        Assert.Equal("Calendars", Assert.IsType<RedirectToActionResult>(await controller.Open(2, CancellationToken.None)).ControllerName);

        var system = Assert.IsType<RedirectToActionResult>(await controller.Open(3, CancellationToken.None));
        Assert.Equal("Index", system.ActionName);
        Assert.Null(system.ControllerName);
    }

    [Fact]
    public async Task Open_ForeignUnknownOrNotDue_IsRejectedAndNothingChanges()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        Assert.IsType<ForbidResult>(await controller.Open(6, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.Open(99, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.Open(5, CancellationToken.None));
        Assert.False(await QueryAsync(db => db.Notifications.Where(n => n.Id == 6 || n.Id == 5).AnyAsync(n => n.IsRead)));
    }

    [Fact]
    public async Task MarkAllAsRead_MarksOnlyOwnNotifications()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(await controller.MarkAllAsRead(CancellationToken.None)).ActionName);
        }

        Assert.True(await QueryAsync(db => db.Notifications.Where(n => n.UserId == AliceId).AllAsync(n => n.IsRead)));
        Assert.False(await QueryAsync(db => db.Notifications.Where(n => n.UserId == BobId).AnyAsync(n => n.IsRead)));
    }

    [Fact]
    public async Task MarkAsReadAndDelete_OnlyForOwnNotifications()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            Assert.IsType<ForbidResult>(await controller.MarkAsRead(6, CancellationToken.None));
            Assert.IsType<ForbidResult>(await controller.Delete(6, CancellationToken.None));
            Assert.IsType<RedirectToActionResult>(await controller.MarkAsRead(3, CancellationToken.None));
            Assert.IsType<RedirectToActionResult>(await controller.Delete(4, CancellationToken.None));
        }

        Assert.True(await QueryAsync(db => db.Notifications.Where(n => n.Id == 3).Select(n => n.IsRead).SingleAsync()));
        Assert.False(await QueryAsync(db => db.Notifications.AnyAsync(n => n.Id == 4)));
        Assert.True(await QueryAsync(db => db.Notifications.AnyAsync(n => n.Id == 6)));
    }

    // --- Navbar bell ---

    private NotificationBellViewComponent CreateBell(ApplicationDbContext context, string? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], authenticationType: "Test");

        return new NotificationBellViewComponent(new NotificationService(new ApplicationUnitOfWork(context), Clock))
        {
            ViewComponentContext = new ViewComponentContext
            {
                ViewContext = new ViewContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } }
            }
        };
    }

    [Fact]
    public async Task Bell_ShowsUnreadCountAndFiveNewestVisibleNotifications()
    {
        await ArrangeDataAsync();
        await ArrangeAsync(db => db.Notifications.AddRange(
            Enumerable.Range(20, 4).Select(i => Notification(i, AliceId, NotificationType.System, hoursAgo: 0))));
        await using var context = Database.CreateContext();

        var result = await CreateBell(context, AliceId).InvokeAsync();

        var model = Assert.IsType<NotificationBellViewModel>(Assert.IsType<ViewViewComponentResult>(result).ViewData!.Model);
        Assert.Equal(7, model.UnreadCount); // 1, 2, 3 and the four new ones; not the read one, not the reminder that is not due
        Assert.Equal(5, model.Recent.Count);
    }

    [Fact]
    public async Task Bell_AnonymousUser_RendersNothing()
    {
        await using var context = Database.CreateContext();

        Assert.IsType<ContentViewComponentResult>(await CreateBell(context, userId: null).InvokeAsync());
    }
}
