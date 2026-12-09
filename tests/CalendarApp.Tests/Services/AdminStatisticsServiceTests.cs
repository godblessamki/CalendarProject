namespace CalendarApp.Tests.Services;

using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Tests.TestHelpers;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

public class AdminStatisticsServiceTests : ServiceTestBase
{
    [Fact]
    public async Task GetAsync_CountsEverything_AndListsTheLatestEvents()
    {
        await ArrangeAsync(db =>
        {
            db.Categories.Add(new Category { Id = 1, Name = "Šport", Color = "#ff8800" });
            db.Calendars.AddRange(
                new Calendar { Id = 1, Name = "A", Color = "#111111", OwnerId = AliceId },
                new Calendar { Id = 2, Name = "B", Color = "#222222", OwnerId = BobId });
            db.Events.AddRange(Enumerable.Range(1, 7).Select(i => new Event
            {
                Id = i, Title = $"Udalosť {i}", CalendarId = 1, StartDate = Now.AddDays(i), EndDate = Now.AddDays(i).AddHours(1), CreatedAt = Now.AddMinutes(i)
            }));
            db.CalendarShares.Add(new CalendarShare { CalendarId = 2, SharedWithUserId = AliceId });
            db.Invitations.AddRange(
                new Invitation { EventId = 1, InvitedUserId = AliceId, InvitedByUserId = BobId, SentAt = Now },
                new Invitation { EventId = 2, InvitedUserId = BobId, InvitedByUserId = AliceId, SentAt = Now, Status = InvitationStatus.Accepted });
            db.Notifications.AddRange(
                new Notification { UserId = AliceId, Message = "a", CreatedAt = Now },
                new Notification { UserId = BobId, Message = "b", CreatedAt = Now, IsRead = true });
        });
        using var services = CreateServices();

        var stats = await services.AdminStatistics.GetAsync();

        Assert.Equal(3, stats.UserCount);
        Assert.Equal((2, 7, 1, 1), (stats.CalendarCount, stats.EventCount, stats.CategoryCount, stats.ShareCount));
        Assert.Equal((1, 1), (stats.PendingInvitationCount, stats.UnreadNotificationCount));
        Assert.Equal(7, stats.EventsNext7Days); // 9..15 December, the clock stands at 8 December noon
        Assert.Equal(["Udalosť 7", "Udalosť 6", "Udalosť 5", "Udalosť 4", "Udalosť 3"], stats.LatestEvents.Select(e => e.Title));
    }
}
