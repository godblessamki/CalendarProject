namespace CalendarApp.Tests.Services;

using CalendarApp.Application.Common;
using CalendarApp.Domain.Entities;
using CalendarApp.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

public class NotificationServiceTests : ServiceTestBase
{
    [Fact]
    public async Task FutureReminders_AreHiddenUntilDue()
    {
        await ArrangeAsync(db => db.Notifications.AddRange(
            new Notification { UserId = AliceId, Message = "Teraz", CreatedAt = Now.AddMinutes(-5) },
            new Notification { UserId = AliceId, Message = "Neskôr", CreatedAt = Now.AddMinutes(-1), RemindAt = Now.AddHours(1) },
            new Notification { UserId = BobId, Message = "Cudzia", CreatedAt = Now }));

        using var services = CreateServices();

        Assert.Equal("Teraz", Assert.Single(await services.Notifications.GetForUserAsync(AliceId)).Message);
        Assert.Equal(1, await services.Notifications.GetUnreadCountAsync(AliceId));
    }

    [Fact]
    public async Task MarkAsReadAsync_OwnNotification_SetsReadAt_ForeignIsForbidden()
    {
        await ArrangeAsync(db => db.Notifications.AddRange(
            new Notification { Id = 1, UserId = AliceId, Message = "A" },
            new Notification { Id = 2, UserId = BobId, Message = "B" }));

        using (var services = CreateServices())
        {
            Assert.True((await services.Notifications.MarkAsReadAsync(1, AliceId)).Succeeded);
            Assert.Equal(ServiceResultStatus.Forbidden, (await services.Notifications.MarkAsReadAsync(2, AliceId)).Status);
        }

        var notifications = await QueryAsync(db => db.Notifications.OrderBy(n => n.Id).ToListAsync());
        Assert.True(notifications[0].IsRead);
        Assert.Equal(Now, notifications[0].ReadAt);
        Assert.False(notifications[1].IsRead);
    }

    [Fact]
    public async Task MarkAllAsReadAsync_PersistsThroughUnitOfWork()
    {
        await ArrangeAsync(db => db.Notifications.AddRange(
            new Notification { UserId = AliceId, Message = "A" },
            new Notification { UserId = AliceId, Message = "B" }));

        using (var services = CreateServices())
        {
            await services.Notifications.MarkAllAsReadAsync(AliceId);
        }

        Assert.Equal(0, await QueryAsync(db => db.Notifications.CountAsync(n => !n.IsRead)));
    }
}
