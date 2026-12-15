namespace CalendarApp.Tests.Controllers.Api;

using CalendarApp.Application.DTOs;
using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Controllers.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

/// <summary>CalendarsApiController and EventsApiController over the real services, Unit of Work and SQLite database.</summary>
public class CalendarsAndEventsApiControllerTests : ServiceTestBase
{
    private (CalendarsApiController Controller, IDisposable Context) CreateCalendars(string userId = AliceId)
    {
        var context = Database.CreateContext();
        var controller = new CalendarsApiController(
            new CalendarService(new ApplicationUnitOfWork(context), new FakeUserService(context), Clock),
            NullLogger<CalendarsApiController>.Instance);
        controller.WithUser(userId, $"{userId}@test.sk");
        return (controller, context);
    }

    private (EventsApiController Controller, IDisposable Context) CreateEvents(string userId = AliceId)
    {
        var context = Database.CreateContext();
        var controller = new EventsApiController(
            new EventService(new ApplicationUnitOfWork(context), new FakeUserService(context), Clock),
            NullLogger<EventsApiController>.Instance);
        controller.WithUser(userId, $"{userId}@test.sk");
        return (controller, context);
    }

    private Task ArrangeDataAsync() => ArrangeAsync(db =>
    {
        db.Calendars.AddRange(
            new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId },
            new Calendar { Id = 2, Name = "Bob", Color = "#222222", OwnerId = BobId },
            new Calendar { Id = 3, Name = "Shared read", Color = "#333333", OwnerId = BobId });
        db.CalendarShares.Add(new CalendarShare { CalendarId = 3, SharedWithUserId = AliceId, AccessLevel = ShareAccessLevel.ReadOnly, IsAccepted = true });
        db.Events.AddRange(
            new Event { Id = 1, CalendarId = 1, Title = "Moja", StartDate = Now.AddDays(1), EndDate = Now.AddDays(1).AddHours(1), CreatedAt = Now, UpdatedAt = Now },
            new Event { Id = 2, CalendarId = 2, Title = "Cudzia", StartDate = Now.AddDays(1), EndDate = Now.AddDays(1).AddHours(1), CreatedAt = Now, UpdatedAt = Now },
            new Event { Id = 3, CalendarId = 3, Title = "Zdieľaná", StartDate = Now.AddDays(2), EndDate = Now.AddDays(2).AddHours(1), CreatedAt = Now, UpdatedAt = Now });
    });

    private static int Status(IActionResult result) => Assert.IsType<ObjectResult>(result).StatusCode!.Value;

    [Fact]
    public async Task Calendars_GetAll_ReturnsOwnedAndSharedCalendarsWithAccess()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateCalendars();
        using var _ = context;

        var list = Assert.IsAssignableFrom<IReadOnlyList<CalendarApiDto>>(Assert.IsType<OkObjectResult>((await controller.GetAll(CancellationToken.None)).Result).Value);

        Assert.Equal(["Alice:Owner", "Shared read:Read"], list.OrderBy(c => c.Name).Select(c => $"{c.Name}:{c.Access}"));
    }

    [Fact]
    public async Task Calendars_GetById_ForbiddenAndNotFoundAreProblemDetails()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateCalendars();
        using var _ = context;

        Assert.Equal("Alice", Assert.IsType<CalendarApiDto>(Assert.IsType<OkObjectResult>(await controller.GetById(1, CancellationToken.None)).Value).Name);
        Assert.Equal(403, Status(await controller.GetById(2, CancellationToken.None)));
        Assert.Equal(404, Status(await controller.GetById(99, CancellationToken.None)));
    }

    [Fact]
    public async Task Calendars_Create_SavesForTheCurrentUserAndReturnsCreated()
    {
        var (controller, context) = CreateCalendars();
        using (context)
        {
            var created = await controller.Create(new CalendarApiDto { Name = " Nový ", Color = "#abcdef", OwnerId = BobId }, CancellationToken.None);

            var result = Assert.IsType<CreatedAtActionResult>(created);
            var dto = Assert.IsType<CalendarApiDto>(result.Value);
            Assert.Equal((nameof(CalendarsApiController.GetById), "Owner"), (result.ActionName, dto.Access));
        }

        var calendar = await QueryAsync(db => db.Calendars.SingleAsync());
        Assert.Equal((AliceId, "Nový"), (calendar.OwnerId, calendar.Name));
    }

    [Fact]
    public async Task Calendars_Update_ChecksIdAndAccess_Delete_RemovesOnlyOwn()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateCalendars();
        using (context)
        {
            Assert.Equal(400, Status(await controller.Update(1, new CalendarApiDto { Id = 5, Name = "N", Color = "#000000" }, CancellationToken.None)));
            Assert.Equal(403, Status(await controller.Update(2, new CalendarApiDto { Name = "N", Color = "#000000" }, CancellationToken.None)));
            Assert.IsType<NoContentResult>(await controller.Update(1, new CalendarApiDto { Name = "Premenovaný", Color = "#000000" }, CancellationToken.None));

            Assert.Equal(403, Status(await controller.Delete(2, CancellationToken.None)));
            Assert.Equal(404, Status(await controller.Delete(99, CancellationToken.None)));
            Assert.IsType<NoContentResult>(await controller.Delete(1, CancellationToken.None));
        }

        Assert.Equal([2, 3], (await QueryAsync(db => db.Calendars.Select(c => c.Id).OrderBy(i => i).ToListAsync())));
    }

    [Fact]
    public async Task Events_GetOccurrences_ExpandsRecurringEventsInTheRange_AndRejectsABadRange()
    {
        await ArrangeAsync(db =>
        {
            db.Calendars.Add(new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId });
            db.Events.Add(new Event
            {
                Id = 1, CalendarId = 1, Title = "Týždenná", StartDate = new DateTime(2026, 12, 7, 9, 0, 0), EndDate = new DateTime(2026, 12, 7, 10, 0, 0),
                Recurrence = RecurrenceType.Weekly, CreatedAt = Now, UpdatedAt = Now
            });
        });
        var (controller, context) = CreateEvents();
        using var _ = context;

        var ok = await controller.GetOccurrences(new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), null, CancellationToken.None);
        var occurrences = Assert.IsAssignableFrom<IReadOnlyList<EventOccurrenceViewModel>>(Assert.IsType<OkObjectResult>(ok.Result).Value);
        Assert.Equal([7, 14, 21, 28], occurrences.Select(o => o.Start.Day));

        foreach (var (from, to) in new[] { (new DateTime(2026, 12, 31), new DateTime(2026, 12, 1)), (new DateTime(2020, 1, 1), new DateTime(2026, 1, 1)) })
        {
            controller.ModelState.Clear();
            Assert.IsType<ValidationProblemDetails>(Assert.IsType<ObjectResult>((await controller.GetOccurrences(from, to, null, CancellationToken.None)).Result).Value);
        }
    }

    [Fact]
    public async Task Events_GetById_RespectsAccess()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateEvents();
        using var _ = context;

        var shared = Assert.IsType<EventApiDto>(Assert.IsType<OkObjectResult>(await controller.GetById(3, CancellationToken.None)).Value);
        Assert.Equal(("Zdieľaná", false), (shared.Title, shared.CanEdit));
        Assert.Equal(403, Status(await controller.GetById(2, CancellationToken.None)));
        Assert.Equal(404, Status(await controller.GetById(99, CancellationToken.None)));
    }

    [Fact]
    public async Task Events_Create_SavesWithRecurrenceAndReminder_ReadOnlyCalendarIsForbidden()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateEvents();
        using (context)
        {
            var created = await controller.Create(new EventApiDto
            {
                Title = "Nová", StartDate = Now.AddDays(3), EndDate = Now.AddDays(3).AddHours(2), CalendarId = 1,
                Recurrence = RecurrenceType.Daily, RecurrenceEndDate = Now.AddDays(10), ReminderMinutes = 15
            }, CancellationToken.None);

            var dto = Assert.IsType<EventApiDto>(Assert.IsType<CreatedAtActionResult>(created).Value);
            Assert.Equal(("Nová", RecurrenceType.Daily, true), (dto.Title, dto.Recurrence, dto.CanEdit));

            var forbidden = await controller.Create(new EventApiDto { Title = "X", StartDate = Now, EndDate = Now.AddHours(1), CalendarId = 3 }, CancellationToken.None);
            Assert.Equal(403, Status(forbidden));
        }

        Assert.Equal(1, await QueryAsync(db => db.Notifications.CountAsync(n => n.UserId == AliceId && n.Type == NotificationType.EventReminder)));
        Assert.Equal(1, await QueryAsync(db => db.Events.CountAsync(e => e.Title == "Nová")));
    }

    [Fact]
    public async Task Events_Update_AndDelete_ChangeOnlyEventsTheUserMayEdit()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateEvents();
        using (context)
        {
            var form = new EventApiDto { Title = "Zmenená", StartDate = Now.AddDays(1), EndDate = Now.AddDays(1).AddHours(3), CalendarId = 1 };

            Assert.Equal(400, Status(await controller.Update(1, new EventApiDto { Id = 7 }, CancellationToken.None)));
            Assert.IsType<NoContentResult>(await controller.Update(1, form, CancellationToken.None));
            Assert.Equal(403, Status(await controller.Update(3, new EventApiDto { Title = "X", StartDate = Now, EndDate = Now.AddHours(1), CalendarId = 3 }, CancellationToken.None)));
            Assert.Equal(404, Status(await controller.Update(99, form, CancellationToken.None)));

            Assert.Equal(403, Status(await controller.Delete(2, CancellationToken.None)));
            Assert.IsType<NoContentResult>(await controller.Delete(1, CancellationToken.None));
        }

        Assert.Equal([2, 3], await QueryAsync(db => db.Events.Select(e => e.Id).OrderBy(i => i).ToListAsync()));
    }
}
