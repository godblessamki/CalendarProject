namespace CalendarApp.Tests.Services;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

public class CalendarServiceTests : ServiceTestBase
{
    [Fact]
    public async Task GetCalendarsForUserAsync_ReturnsOwnedAndAcceptedSharedCalendarsOnly()
    {
        await ArrangeAsync(db =>
        {
            db.Calendars.AddRange(
                new Calendar { Id = 1, Name = "Alice personal", Color = "#111111", OwnerId = AliceId },
                new Calendar { Id = 2, Name = "Bob work", Color = "#222222", OwnerId = BobId },
                new Calendar { Id = 3, Name = "Bob pending", Color = "#333333", OwnerId = BobId },
                new Calendar { Id = 4, Name = "Carol private", Color = "#444444", OwnerId = CarolId });
            db.CalendarShares.AddRange(
                new CalendarShare { CalendarId = 2, SharedWithUserId = AliceId, AccessLevel = ShareAccessLevel.ReadOnly, IsAccepted = true },
                new CalendarShare { CalendarId = 3, SharedWithUserId = AliceId, AccessLevel = ShareAccessLevel.ReadWrite, IsAccepted = false });
        });

        using var services = CreateServices();
        var calendars = await services.Calendars.GetCalendarsForUserAsync(AliceId);

        Assert.Collection(calendars,
            own =>
            {
                Assert.Equal("Alice personal", own.Name);
                Assert.Equal(CalendarAccess.Owner, own.Access);
            },
            shared =>
            {
                Assert.Equal("Bob work", shared.Name);
                Assert.Equal(CalendarAccess.Read, shared.Access);
                Assert.Equal("Bob Kovac", shared.OwnerName);
                Assert.False(shared.CanEditEvents);
            });
    }

    [Fact]
    public async Task CreateAsync_PersistsCalendarOwnedByUser()
    {
        int id;
        using (var services = CreateServices())
        {
            var result = await services.Calendars.CreateAsync(
                new CalendarFormViewModel { Name = "  School  ", Description = " ", Color = "#ff2e88" }, AliceId);

            Assert.True(result.Succeeded);
            id = result.Value;
        }

        var calendar = await QueryAsync(db => db.Calendars.SingleAsync(c => c.Id == id));
        Assert.Equal("School", calendar.Name);
        Assert.Null(calendar.Description);
        Assert.Equal(AliceId, calendar.OwnerId);
        Assert.Equal(Now, calendar.CreatedAt);
    }

    [Fact]
    public async Task GetDetailAsync_WithoutAccess_IsForbidden()
    {
        await ArrangeAsync(db => db.Calendars.Add(new Calendar { Id = 1, Name = "Bob", Color = "#000000", OwnerId = BobId }));

        using var services = CreateServices();
        var result = await services.Calendars.GetDetailAsync(1, AliceId);

        Assert.Equal(ServiceResultStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task DeleteAsync_ByUserWithManageShare_IsForbiddenAndKeepsCalendar()
    {
        await ArrangeAsync(db =>
        {
            db.Calendars.Add(new Calendar { Id = 1, Name = "Bob", Color = "#000000", OwnerId = BobId });
            db.CalendarShares.Add(new CalendarShare { CalendarId = 1, SharedWithUserId = AliceId, AccessLevel = ShareAccessLevel.Manage, IsAccepted = true });
        });

        using (var services = CreateServices())
        {
            var result = await services.Calendars.DeleteAsync(1, AliceId);
            Assert.Equal(ServiceResultStatus.Forbidden, result.Status);
        }

        Assert.True(await QueryAsync(db => db.Calendars.AnyAsync(c => c.Id == 1)));
    }

    [Fact]
    public async Task DeleteAsync_ByOwner_RemovesCalendarWithItsEvents()
    {
        await ArrangeAsync(db =>
        {
            db.Calendars.Add(new Calendar { Id = 1, Name = "Alice", Color = "#000000", OwnerId = AliceId });
            db.Events.Add(new Event { Title = "E", CalendarId = 1, StartDate = Now, EndDate = Now.AddHours(1) });
        });

        using (var services = CreateServices())
        {
            Assert.True((await services.Calendars.DeleteAsync(1, AliceId)).Succeeded);
        }

        Assert.False(await QueryAsync(db => db.Calendars.AnyAsync()));
        Assert.False(await QueryAsync(db => db.Events.AnyAsync()));
    }
}
