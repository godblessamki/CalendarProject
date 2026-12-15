namespace CalendarApp.Tests.Services;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

public class AdminCalendarServiceTests : ServiceTestBase
{
    private Task ArrangeCalendarsAsync(int count = 3) => ArrangeAsync(db =>
    {
        db.Calendars.AddRange(
            new Calendar { Id = 1, Name = "Hideout", Description = "My stuff", Color = "#111111", OwnerId = AliceId },
            new Calendar { Id = 2, Name = "Heists", Color = "#222222", OwnerId = AliceId },
            new Calendar { Id = 3, Name = "Crew", Color = "#333333", OwnerId = BobId });
        db.Events.Add(new Event { Id = 1, Title = "Porada", CalendarId = 3, StartDate = Now, EndDate = Now.AddHours(1) });
        db.CalendarShares.Add(new CalendarShare { CalendarId = 3, SharedWithUserId = AliceId, IsAccepted = true });
    });

    [Fact]
    public async Task GetPagedAsync_ReturnsOwnersAndCounts_PagedByName()
    {
        await ArrangeCalendarsAsync();
        using var services = CreateServices();

        var page = await services.AdminCalendars.GetPagedAsync(new AdminListQuery());

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(["Crew", "Heists", "Hideout"], page.Items.Select(c => c.Name));
        var team = page.Items.Single(c => c.Name == "Crew");
        Assert.Equal(("Bob Kovac", "bob@test.com", 1, 1), (team.OwnerName, team.OwnerEmail, team.EventCount, team.ShareCount));
    }

    [Fact]
    public async Task GetPagedAsync_SearchesNameAndDescription_AndFiltersByOwner()
    {
        await ArrangeCalendarsAsync();
        using var services = CreateServices();

        var byDescription = await services.AdminCalendars.GetPagedAsync(new AdminListQuery { Search = "stuff" });
        var byOwner = await services.AdminCalendars.GetPagedAsync(new AdminListQuery { UserId = AliceId });

        Assert.Equal("Hideout", Assert.Single(byDescription.Items).Name);
        Assert.Equal(["Heists", "Hideout"], byOwner.Items.Select(c => c.Name));
    }

    [Fact]
    public async Task GetPagedAsync_SecondPageHoldsTheRest()
    {
        await ArrangeAsync(db => db.Calendars.AddRange(Enumerable.Range(1, 17)
            .Select(i => new Calendar { Id = i, Name = $"K{i:D2}", Color = "#000000", OwnerId = AliceId })));
        using var services = CreateServices();

        var page = await services.AdminCalendars.GetPagedAsync(new AdminListQuery { Page = 2 });

        Assert.Equal((17, 2, 2, true), (page.TotalCount, page.TotalPages, page.Items.Count, page.HasPrevious));
        Assert.False(page.HasNext);
    }

    [Fact]
    public async Task GetDetailAsync_AnyCalendarWithEventsAndShares_NoOwnershipCheck()
    {
        await ArrangeCalendarsAsync();
        using var services = CreateServices();

        var result = await services.AdminCalendars.GetDetailAsync(3);

        Assert.True(result.Succeeded);
        Assert.Equal(("Crew", "Bob Kovac", CalendarAccess.Owner), (result.Value!.Name, result.Value.OwnerName, result.Value.Access));
        Assert.Single(result.Value.Events);
        Assert.Equal("alice@test.com", Assert.Single(result.Value.Shares).SharedWithEmail);
        Assert.Equal(ServiceResultStatus.NotFound, (await services.AdminCalendars.GetDetailAsync(99)).Status);
    }

    [Fact]
    public async Task CreateAsync_AssignsOwnerByEmail_UnknownEmailIsFieldError()
    {
        using (var services = CreateServices())
        {
            var created = await services.AdminCalendars.CreateAsync(new AdminCalendarFormViewModel { Name = "New", Color = "#abcdef", OwnerEmail = "carol@test.com" });
            Assert.True(created.Succeeded);

            var unknown = await services.AdminCalendars.CreateAsync(new AdminCalendarFormViewModel { Name = "X", Color = "#abcdef", OwnerEmail = "nobody@test.com" });
            Assert.Equal(ServiceResultStatus.Invalid, unknown.Status);
            Assert.Equal(nameof(AdminCalendarFormViewModel.OwnerEmail), Assert.Single(unknown.Errors).Field);
        }

        var calendar = await QueryAsync(db => db.Calendars.SingleAsync());
        Assert.Equal((CarolId, "New"), (calendar.OwnerId, calendar.Name));
    }

    [Fact]
    public async Task UpdateAsync_ChangesFieldsAndTransfersOwnership_DroppingTheNewOwnersShare()
    {
        await ArrangeCalendarsAsync();
        using (var services = CreateServices())
        {
            var form = (await services.AdminCalendars.GetForEditAsync(3)).Value!;
            Assert.Equal("bob@test.com", form.OwnerEmail);

            form.Name = "Crew A";
            form.OwnerEmail = "alice@test.com"; // Alice already has a share of the calendar
            Assert.True((await services.AdminCalendars.UpdateAsync(form)).Succeeded);
        }

        var calendar = await QueryAsync(db => db.Calendars.SingleAsync(c => c.Id == 3));
        Assert.Equal(("Crew A", AliceId), (calendar.Name, calendar.OwnerId));
        Assert.False(await QueryAsync(db => db.CalendarShares.AnyAsync()));
    }

    [Fact]
    public async Task DeleteAsync_RemovesCalendarWithEventsAndShares_UnknownIsNotFound()
    {
        await ArrangeCalendarsAsync();
        using (var services = CreateServices())
        {
            Assert.True((await services.AdminCalendars.DeleteAsync(3)).Succeeded);
            Assert.Equal(ServiceResultStatus.NotFound, (await services.AdminCalendars.DeleteAsync(3)).Status);
        }

        Assert.False(await QueryAsync(db => db.Calendars.AnyAsync(c => c.Id == 3)));
        Assert.False(await QueryAsync(db => db.Events.AnyAsync()));
        Assert.False(await QueryAsync(db => db.CalendarShares.AnyAsync()));
    }
}
