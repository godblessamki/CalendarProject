namespace CalendarApp.Tests.Services;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

public class AdminNotificationServiceTests : ServiceTestBase
{
    private Task ArrangeDataAsync() => ArrangeAsync(db =>
    {
        db.Calendars.Add(new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId });
        db.Events.Add(new Event { Id = 1, Title = "Dinner", CalendarId = 1, StartDate = Now.AddDays(3), EndDate = Now.AddDays(3).AddHours(2) });
        db.Notifications.AddRange(
            new Notification { Id = 1, UserId = AliceId, Type = NotificationType.System, Message = "Vitajte", CreatedAt = Now.AddHours(-3) },
            new Notification { Id = 2, UserId = BobId, Type = NotificationType.EventInvitation, Message = "Invitation to dinner", CreatedAt = Now.AddHours(-2), EventId = 1, IsRead = true, ReadAt = Now },
            // A reminder that is not due yet is hidden from its user but the admin sees it.
            new Notification { Id = 3, UserId = AliceId, Type = NotificationType.EventReminder, Message = "Pripomienka", CreatedAt = Now.AddHours(-1), EventId = 1, RemindAt = Now.AddDays(2) });
    });

    [Fact]
    public async Task GetPagedAsync_ListsEveryonesNotificationsNewestFirst_IncludingFutureReminders()
    {
        await ArrangeDataAsync();
        using var services = CreateServices();

        var page = await services.AdminNotifications.GetPagedAsync(new AdminListQuery());

        Assert.Equal([3, 2, 1], page.Items.Select(n => n.Id));
        var invitation = page.Items.Single(n => n.Id == 2);
        Assert.Equal(("Bob Kovac", "bob@test.com", "Dinner"), (invitation.UserName, invitation.UserEmail, invitation.EventTitle));
    }

    [Fact]
    public async Task GetPagedAsync_FiltersByTextUserTypeAndReadState()
    {
        await ArrangeDataAsync();
        using var services = CreateServices();

        Assert.Equal(2, Assert.Single((await services.AdminNotifications.GetPagedAsync(new AdminListQuery { Search = "DINNER" })).Items).Id);
        Assert.Equal([3, 1], (await services.AdminNotifications.GetPagedAsync(new AdminListQuery { UserId = AliceId })).Items.Select(n => n.Id));
        Assert.Equal(3, Assert.Single((await services.AdminNotifications.GetPagedAsync(new AdminListQuery { Type = NotificationType.EventReminder })).Items).Id);
        Assert.Equal(2, Assert.Single((await services.AdminNotifications.GetPagedAsync(new AdminListQuery { IsRead = true })).Items).Id);
        Assert.Equal(2, (await services.AdminNotifications.GetPagedAsync(new AdminListQuery { IsRead = false })).TotalCount);
    }

    [Fact]
    public async Task CreateAsync_NotifiesTheUserWithThatEmail_UnknownEmailIsFieldError()
    {
        using (var services = CreateServices())
        {
            var created = await services.AdminNotifications.CreateAsync(new AdminNotificationFormViewModel { UserEmail = "carol@test.com", Message = "  Maintenance  ", Type = NotificationType.System });
            Assert.True(created.Succeeded);

            var unknown = await services.AdminNotifications.CreateAsync(new AdminNotificationFormViewModel { UserEmail = "nobody@test.com", Message = "X" });
            Assert.Equal(nameof(AdminNotificationFormViewModel.UserEmail), Assert.Single(unknown.Errors).Field);
        }

        var notification = await QueryAsync(db => db.Notifications.SingleAsync());
        Assert.Equal((CarolId, "Maintenance", NotificationType.System, false, Now), (notification.UserId, notification.Message, notification.Type, notification.IsRead, notification.CreatedAt));

        // The user sees it at once.
        using var check = CreateServices();
        Assert.Equal(1, await check.Notifications.GetUnreadCountAsync(CarolId));
    }

    [Fact]
    public async Task UpdateAsync_ChangesTextTypeAndReadState_ButNotTheRecipient()
    {
        await ArrangeDataAsync();
        using (var services = CreateServices())
        {
            var form = (await services.AdminNotifications.GetForEditAsync(1)).Value!;
            Assert.Equal("alice@test.com", form.UserEmail);

            form.Message = "New message";
            form.Type = NotificationType.CalendarShared;
            form.IsRead = true;
            form.UserEmail = "carol@test.com"; // ignored
            Assert.True((await services.AdminNotifications.UpdateAsync(form)).Succeeded);
        }

        var notification = await QueryAsync(db => db.Notifications.SingleAsync(n => n.Id == 1));
        Assert.Equal(("New message", NotificationType.CalendarShared, true, AliceId, Now), (notification.Message, notification.Type, notification.IsRead, notification.UserId, notification.ReadAt));
    }

    [Fact]
    public async Task DetailAndDelete_UnknownIsNotFound_DeleteRemovesRow()
    {
        await ArrangeDataAsync();
        using (var services = CreateServices())
        {
            Assert.Equal(ServiceResultStatus.NotFound, (await services.AdminNotifications.GetDetailAsync(99)).Status);
            Assert.True((await services.AdminNotifications.DeleteAsync(1)).Succeeded);
            Assert.Equal(ServiceResultStatus.NotFound, (await services.AdminNotifications.DeleteAsync(1)).Status);
        }

        Assert.Equal(2, await QueryAsync(db => db.Notifications.CountAsync()));
    }
}
