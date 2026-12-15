namespace CalendarApp.Tests.Services;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

public class AdminEventServiceTests : ServiceTestBase
{
    private static readonly DateTime Start = new(2026, 12, 20, 18, 0, 0);

    private Task ArrangeDataAsync() => ArrangeAsync(db =>
    {
        db.Calendars.AddRange(
            new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId },
            new Calendar { Id = 2, Name = "Bob", Color = "#222222", OwnerId = BobId });
        db.Categories.Add(new Category { Id = 1, Name = "Sport", Color = "#ff8800" });
        db.Events.AddRange(
            new Event { Id = 1, Title = "Football", Location = "Ihrisko", CalendarId = 1, CategoryId = 1, StartDate = Start, EndDate = Start.AddHours(2) },
            new Event { Id = 2, Title = "Porada", CalendarId = 2, StartDate = Start.AddDays(1), EndDate = Start.AddDays(1).AddHours(1) },
            new Event { Id = 3, Title = "Obed", CalendarId = 2, StartDate = Start.AddDays(2), EndDate = Start.AddDays(2).AddHours(1) });
        db.Invitations.Add(new Invitation { Id = 1, EventId = 2, InvitedUserId = AliceId, InvitedByUserId = BobId, SentAt = Now });
    });

    private static EventCreateViewModel NewEvent(int calendarId) => new()
    {
        Title = "New", StartDate = Start, EndDate = Start.AddHours(1), CalendarId = calendarId
    };

    [Fact]
    public async Task GetPagedAsync_ShowsEventsOfAllCalendars_NewestStartFirst()
    {
        await ArrangeDataAsync();
        using var services = CreateServices();

        var page = await services.AdminEvents.GetPagedAsync(new AdminListQuery());

        Assert.Equal(["Obed", "Porada", "Football"], page.Items.Select(e => e.Title));
        Assert.Equal("Sport", page.Items.Single(e => e.Title == "Football").CategoryName);
        Assert.All(page.Items, e => Assert.True(e.CanEdit));
    }

    [Fact]
    public async Task GetPagedAsync_SearchAndFilters()
    {
        await ArrangeDataAsync();
        using var services = CreateServices();

        var byLocation = await services.AdminEvents.GetPagedAsync(new AdminListQuery { Search = "ihrisko" });
        var byCalendar = await services.AdminEvents.GetPagedAsync(new AdminListQuery { CalendarId = 2 });
        var byCategory = await services.AdminEvents.GetPagedAsync(new AdminListQuery { CategoryId = 1 });
        var combined = await services.AdminEvents.GetPagedAsync(new AdminListQuery { CalendarId = 2, Search = "obed" });

        Assert.Equal("Football", Assert.Single(byLocation.Items).Title);
        Assert.Equal(2, byCalendar.TotalCount);
        Assert.Equal("Football", Assert.Single(byCategory.Items).Title);
        Assert.Equal("Obed", Assert.Single(combined.Items).Title);
    }

    [Fact]
    public async Task GetDetailAsync_IncludesInvitationsWithNames()
    {
        await ArrangeDataAsync();
        using var services = CreateServices();

        var result = await services.AdminEvents.GetDetailAsync(2);

        var invitation = Assert.Single(result.Value!.Invitations);
        Assert.Equal(("Alice Novak", "Bob Kovac"), (invitation.InvitedUserName, invitation.InvitedByName));
        Assert.Equal(ServiceResultStatus.NotFound, (await services.AdminEvents.GetDetailAsync(99)).Status);
    }

    [Fact]
    public async Task GetCreateModelAsync_OffersAllCalendarsAndCategories()
    {
        await ArrangeDataAsync();
        using var services = CreateServices();

        var model = await services.AdminEvents.GetCreateModelAsync(calendarId: 2);

        Assert.Equal(["Alice", "Bob"], model.AvailableCalendars.Select(c => c.Name));
        Assert.Single(model.AvailableCategories);
        Assert.Equal(2, model.CalendarId);
    }

    [Fact]
    public async Task CreateAsync_InAnyCalendar_NoAccessCheck()
    {
        await ArrangeDataAsync();
        int id;
        using (var services = CreateServices())
        {
            var result = await services.AdminEvents.CreateAsync(NewEvent(calendarId: 2));
            Assert.True(result.Succeeded);
            id = result.Value;
        }

        var ev = await QueryAsync(db => db.Events.SingleAsync(e => e.Id == id));
        Assert.Equal(("New", 2, Now), (ev.Title, ev.CalendarId, ev.CreatedAt));
    }

    [Fact]
    public async Task CreateAndUpdate_ValidateDatesCategoryAndCalendar()
    {
        await ArrangeDataAsync();
        using var services = CreateServices();

        var backwards = NewEvent(1);
        backwards.EndDate = backwards.StartDate;
        var unknownCategory = NewEvent(1);
        unknownCategory.CategoryId = 99;
        var unknownCalendar = NewEvent(99);

        Assert.Equal(nameof(EventCreateViewModel.EndDate), Assert.Single((await services.AdminEvents.CreateAsync(backwards)).Errors).Field);
        Assert.Equal(nameof(EventCreateViewModel.CategoryId), Assert.Single((await services.AdminEvents.CreateAsync(unknownCategory)).Errors).Field);
        Assert.Equal(nameof(EventCreateViewModel.CalendarId), Assert.Single((await services.AdminEvents.CreateAsync(unknownCalendar)).Errors).Field);

        var edit = new EventEditViewModel { Id = 1, Title = "X", StartDate = Start, EndDate = Start.AddHours(-1), CalendarId = 1 };
        Assert.Equal(ServiceResultStatus.Invalid, (await services.AdminEvents.UpdateAsync(edit)).Status);
        Assert.Equal(3, await QueryAsync(db => db.Events.CountAsync()));
    }

    [Fact]
    public async Task UpdateAsync_MovesEventToAnotherCalendar_AndUnknownIsNotFound()
    {
        await ArrangeDataAsync();
        using (var services = CreateServices())
        {
            var edit = (await services.AdminEvents.GetForEditAsync(1)).Value!;
            edit.Title = "Tenis";
            edit.CalendarId = 2;
            Assert.True((await services.AdminEvents.UpdateAsync(edit)).Succeeded);

            edit.Id = 99;
            Assert.Equal(ServiceResultStatus.NotFound, (await services.AdminEvents.UpdateAsync(edit)).Status);
        }

        var ev = await QueryAsync(db => db.Events.SingleAsync(e => e.Id == 1));
        Assert.Equal(("Tenis", 2, Now), (ev.Title, ev.CalendarId, ev.UpdatedAt));
    }

    [Fact]
    public async Task DeleteAsync_RemovesEventWithItsInvitations()
    {
        await ArrangeDataAsync();
        using (var services = CreateServices())
        {
            Assert.True((await services.AdminEvents.DeleteAsync(2)).Succeeded);
            Assert.Equal(ServiceResultStatus.NotFound, (await services.AdminEvents.DeleteAsync(2)).Status);
        }

        Assert.False(await QueryAsync(db => db.Events.AnyAsync(e => e.Id == 2)));
        Assert.False(await QueryAsync(db => db.Invitations.AnyAsync()));
    }
}
