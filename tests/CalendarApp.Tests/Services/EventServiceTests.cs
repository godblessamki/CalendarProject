namespace CalendarApp.Tests.Services;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

public class EventServiceTests : ServiceTestBase
{
    private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0);

    private Task ArrangeCalendarsAsync(ShareAccessLevel? aliceAccessToBobsCalendar = null) => ArrangeAsync(db =>
    {
        db.Calendars.AddRange(
            new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId },
            new Calendar { Id = 2, Name = "Bob", Color = "#222222", OwnerId = BobId });
        db.Categories.Add(new Category { Id = 1, Name = "Lecture", Color = "#00ffff", Icon = "bi-mortarboard" });
        db.Events.Add(new Event { Id = 10, Title = "Bobova porada", CalendarId = 2, StartDate = Start, EndDate = Start.AddHours(1) });
        if (aliceAccessToBobsCalendar is ShareAccessLevel level)
        {
            db.CalendarShares.Add(new CalendarShare { CalendarId = 2, SharedWithUserId = AliceId, AccessLevel = level, IsAccepted = true });
        }
    });

    private static EventCreateViewModel NewEvent(int calendarId = 1) => new()
    {
        Title = "Prednáška",
        StartDate = Start,
        EndDate = Start.AddHours(2),
        CalendarId = calendarId,
        CategoryId = 1
    };

    [Fact]
    public async Task CreateAsync_ValidModel_PersistsEvent()
    {
        await ArrangeCalendarsAsync();

        int id;
        using (var services = CreateServices())
        {
            var result = await services.Events.CreateAsync(NewEvent(), AliceId);
            Assert.True(result.Succeeded);
            id = result.Value;
        }

        var ev = await QueryAsync(db => db.Events.Include(e => e.Category).SingleAsync(e => e.Id == id));
        Assert.Equal("Prednáška", ev.Title);
        Assert.Equal(1, ev.CalendarId);
        Assert.Equal("Lecture", ev.Category?.Name);
        Assert.Equal(Now, ev.CreatedAt);
    }

    [Fact]
    public async Task CreateAsync_EndNotAfterStart_IsInvalidAndSavesNothing()
    {
        await ArrangeCalendarsAsync();
        var model = NewEvent();
        model.EndDate = model.StartDate;

        using (var services = CreateServices())
        {
            var result = await services.Events.CreateAsync(model, AliceId);

            Assert.Equal(ServiceResultStatus.Invalid, result.Status);
            Assert.Contains(result.Errors, e => e.Field == nameof(EventCreateViewModel.EndDate));
        }

        Assert.Equal(1, await QueryAsync(db => db.Events.CountAsync()));
    }

    [Fact]
    public async Task CreateAsync_UnknownCategory_IsInvalid()
    {
        await ArrangeCalendarsAsync();
        var model = NewEvent();
        model.CategoryId = 999;

        using var services = CreateServices();
        var result = await services.Events.CreateAsync(model, AliceId);

        Assert.Equal(ServiceResultStatus.Invalid, result.Status);
        Assert.Contains(result.Errors, e => e.Field == nameof(EventCreateViewModel.CategoryId));
    }

    [Fact]
    public async Task CreateAsync_InForeignCalendar_IsForbidden()
    {
        await ArrangeCalendarsAsync();

        using var services = CreateServices();
        var result = await services.Events.CreateAsync(NewEvent(calendarId: 2), AliceId);

        Assert.Equal(ServiceResultStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task ReadOnlyShare_AllowsDetailButNotEditOrDelete()
    {
        await ArrangeCalendarsAsync(ShareAccessLevel.ReadOnly);

        using (var services = CreateServices())
        {
            var detail = await services.Events.GetDetailAsync(10, AliceId);
            Assert.True(detail.Succeeded);
            Assert.False(detail.Value!.CanEdit);

            Assert.Equal(ServiceResultStatus.Forbidden, (await services.Events.GetForEditAsync(10, AliceId)).Status);
            Assert.Equal(ServiceResultStatus.Forbidden, (await services.Events.DeleteAsync(10, AliceId)).Status);
        }

        Assert.True(await QueryAsync(db => db.Events.AnyAsync(e => e.Id == 10)));
    }

    [Fact]
    public async Task ReadWriteShare_AllowsUpdateAndDelete()
    {
        await ArrangeCalendarsAsync(ShareAccessLevel.ReadWrite);

        using (var services = CreateServices())
        {
            var edit = await services.Events.GetForEditAsync(10, AliceId);
            Assert.True(edit.Succeeded);

            var model = edit.Value!;
            model.Title = "Presunutá porada";
            model.StartDate = Start.AddDays(1);
            model.EndDate = Start.AddDays(1).AddHours(1);
            Assert.True((await services.Events.UpdateAsync(model, AliceId)).Succeeded);
        }

        Assert.Equal("Presunutá porada", await QueryAsync(db => db.Events.Where(e => e.Id == 10).Select(e => e.Title).SingleAsync()));

        using (var services = CreateServices())
        {
            Assert.True((await services.Events.DeleteAsync(10, AliceId)).Succeeded);
        }

        Assert.False(await QueryAsync(db => db.Events.AnyAsync(e => e.Id == 10)));
    }

    [Fact]
    public async Task GetOccurrencesAsync_ExpandsWeeklyRecurrenceUntilItsEndDate()
    {
        await ArrangeAsync(db =>
        {
            db.Calendars.Add(new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId });
            db.Events.Add(new Event
            {
                Title = "Tréning",
                CalendarId = 1,
                StartDate = Start,
                EndDate = Start.AddHours(1),
                Recurrence = RecurrenceType.Weekly,
                RecurrenceEndDate = new DateTime(2026, 12, 22)
            });
        });

        using var services = CreateServices();

        var december = await services.Events.GetOccurrencesAsync(AliceId, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31, 23, 59, 59));
        Assert.Equal([1, 8, 15, 22], december.Select(o => o.Start.Day));
        Assert.All(december, o => Assert.True(o.IsRecurring));
        Assert.All(december, o => Assert.Equal(TimeSpan.FromHours(1), o.End - o.Start));

        var middle = await services.Events.GetOccurrencesAsync(AliceId, new DateTime(2026, 12, 10), new DateTime(2026, 12, 20));
        Assert.Equal(new DateTime(2026, 12, 15, 10, 0, 0), Assert.Single(middle).Start);
    }

    [Fact]
    public async Task GetOccurrencesAsync_SkipsCalendarsWithoutAccess()
    {
        await ArrangeCalendarsAsync();
        await ArrangeAsync(db => db.Events.Add(new Event { Title = "Môj", CalendarId = 1, StartDate = Start, EndDate = Start.AddHours(1) }));

        using var services = CreateServices();
        var occurrences = await services.Events.GetOccurrencesAsync(AliceId, Start.AddDays(-1), Start.AddDays(1));

        Assert.Equal("Môj", Assert.Single(occurrences).Title);
    }
}
