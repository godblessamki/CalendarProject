namespace CalendarApp.Tests.Controllers;

using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

/// <summary>EventsController over the real EventService/CalendarService, Unit of Work and SQLite database.</summary>
public class EventsControllerTests : ServiceTestBase
{
    private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0);

    private (EventsController Controller, IDisposable Context) CreateController(string userId = AliceId)
    {
        var context = Database.CreateContext();
        var unitOfWork = new ApplicationUnitOfWork(context);
        var users = new FakeUserService(context);
        var controller = new EventsController(
            new EventService(unitOfWork, users, Clock),
            new CalendarService(unitOfWork, users, Clock),
            Clock,
            NullLogger<EventsController>.Instance);

        controller.WithUser(userId, $"{userId}@test.sk");
        return (controller, context);
    }

    /// <summary>Alice owns calendar 1, Bob owns calendar 2; Alice's access to Bob's calendar is optional.</summary>
    private Task ArrangeDataAsync(ShareAccessLevel? aliceAccessToBobsCalendar = null) => ArrangeAsync(db =>
    {
        db.Calendars.AddRange(
            new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId },
            new Calendar { Id = 2, Name = "Bob", Color = "#222222", OwnerId = BobId });
        db.Categories.Add(new Category { Id = 1, Name = "Lecture", Color = "#00ffff" });
        db.Events.AddRange(
            new Event { Id = 10, Title = "Aliciina porada", CalendarId = 1, StartDate = Start, EndDate = Start.AddHours(1) },
            new Event { Id = 11, Title = "Bobova porada", CalendarId = 2, StartDate = Start.AddDays(1), EndDate = Start.AddDays(1).AddHours(1) },
            new Event
            {
                Id = 12, Title = "Týždenný tréning", CalendarId = 1, StartDate = Start.AddDays(2), EndDate = Start.AddDays(2).AddHours(1),
                Recurrence = RecurrenceType.Weekly, RecurrenceEndDate = new DateTime(2026, 12, 31)
            });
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

    private static EventEditViewModel EditOf(int id, int calendarId, string title) => new()
    {
        Id = id,
        Title = title,
        StartDate = Start,
        EndDate = Start.AddHours(1),
        CalendarId = calendarId
    };

    // --- Index ---

    [Fact]
    public async Task Index_ShowsOnlyAccessibleEvents_AndExpandsRecurrence()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Index(2026, 12, null, CancellationToken.None);

        var model = Assert.IsType<EventListViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.DoesNotContain(model.Occurrences, o => o.Title == "Bobova porada");
        Assert.Single(model.Occurrences, o => o.Title == "Aliciina porada");
        // Weekly from 3 Dec until 31 Dec: 3, 10, 17, 24, 31.
        Assert.Equal(5, model.Occurrences.Count(o => o.Title == "Týždenný tréning"));
    }

    [Fact]
    public async Task Index_SharedCalendar_IsIncluded_AndCalendarFilterNarrowsList()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadOnly);
        var (controller, context) = CreateController();
        using var _ = context;

        var all = Assert.IsType<EventListViewModel>(Assert.IsType<ViewResult>(await controller.Index(2026, 12, null, CancellationToken.None)).Model);
        var filtered = Assert.IsType<EventListViewModel>(Assert.IsType<ViewResult>(await controller.Index(2026, 12, 2, CancellationToken.None)).Model);

        Assert.Contains(all.Occurrences, o => o.Title == "Bobova porada");
        Assert.Equal("Bobova porada", Assert.Single(filtered.Occurrences).Title);
        Assert.Equal(2, filtered.CalendarId);
    }

    [Fact]
    public async Task Index_InvalidMonth_FallsBackToCurrentMonth()
    {
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Index(2026, 13, null, CancellationToken.None);

        var model = Assert.IsType<EventListViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(12, model.Month); // the fixed clock says 8 December 2026
        Assert.Equal(2026, model.Year);
        Assert.Equal(new DateTime(2026, 11, 1), model.PreviousMonth);
    }

    // --- Week and day ---

    [Fact]
    public async Task Week_ShowsMondayToSunday_WithTheRecurringOccurrenceOfThatWeek()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Week(new DateTime(2026, 12, 10), CancellationToken.None);

        var model = Assert.IsType<EventTimelinePageViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(CalendarViewMode.Week, model.Header.Mode);
        Assert.Equal(7, model.Timeline.Days.Count);
        Assert.Equal(new DateTime(2026, 12, 7), model.Timeline.Days[0].Date);
        var training = Assert.Single(model.Timeline.Days.SelectMany(d => d.Items));
        Assert.Equal("Týždenný tréning", training.Occurrence.Title);
        Assert.Equal(new DateTime(2026, 12, 10), model.Timeline.Days.Single(d => d.Items.Count > 0).Date);
        Assert.Single(model.Calendars); // Alice sees only her own calendar
    }

    [Fact]
    public async Task Day_WithoutDate_ShowsTodayAndNeverOtherUsersEvents()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var today = Assert.IsType<EventTimelinePageViewModel>(Assert.IsType<ViewResult>(await controller.Day(null, CancellationToken.None)).Model);
        var bobsDay = Assert.IsType<EventTimelinePageViewModel>(Assert.IsType<ViewResult>(await controller.Day(new DateTime(2026, 12, 2), CancellationToken.None)).Model);

        var day = Assert.Single(today.Timeline.Days);
        Assert.True(day.IsToday);
        Assert.Equal(new DateTime(2026, 12, 8), day.Date);
        Assert.Empty(bobsDay.Timeline.Days[0].Items); // Bob's event on 2 December is not shared with Alice
    }

    [Fact]
    public async Task Index_HeaderAnchorIsTodayInTheCurrentMonth_AndTheFirstElsewhere()
    {
        var (controller, context) = CreateController();
        using var _ = context;

        var current = Assert.IsType<EventListViewModel>(Assert.IsType<ViewResult>(await controller.Index(2026, 12, null, CancellationToken.None)).Model);
        var other = Assert.IsType<EventListViewModel>(Assert.IsType<ViewResult>(await controller.Index(2027, 2, null, CancellationToken.None)).Model);

        Assert.Equal(new DateTime(2026, 12, 8), current.Header.Anchor);
        Assert.True(current.Header.IsCurrentPeriod);
        Assert.Equal(new DateTime(2027, 2, 1), other.Header.Anchor);
        Assert.False(other.Header.IsCurrentPeriod);
        Assert.Equal(new DateTime(2027, 1, 1), other.Header.Previous);
    }

    // --- Details ---

    [Fact]
    public async Task Details_OwnEvent_ReturnsView_ForeignEventForbids_UnknownNotFound()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var own = await controller.Details(10, CancellationToken.None);
        Assert.Equal("Aliciina porada", Assert.IsType<EventViewModel>(Assert.IsType<ViewResult>(own).Model).Title);
        Assert.IsType<ForbidResult>(await controller.Details(11, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.Details(99, CancellationToken.None));
    }

    [Fact]
    public async Task Details_InvitedUser_MayReadForeignEvent()
    {
        await ArrangeDataAsync();
        await ArrangeAsync(db => db.Invitations.Add(new Invitation { EventId = 11, InvitedUserId = AliceId, InvitedByUserId = BobId, SentAt = Now }));
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Details(11, CancellationToken.None);

        var model = Assert.IsType<EventViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.False(model.CanEdit);
    }

    // --- Create ---

    [Fact]
    public async Task Create_Get_PreselectsRequestedCalendar_AndListsOnlyWritableCalendars()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadOnly);
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Create(1, null, CancellationToken.None);

        var model = Assert.IsType<EventCreateViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(1, model.CalendarId);
        Assert.Equal(["Alice"], model.AvailableCalendars.Select(c => c.Name));
        Assert.Single(model.AvailableCategories);
    }

    [Fact]
    public async Task Create_Valid_SavesAndRedirectsToDetails()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        int newId;
        using (context)
        {
            var result = await controller.Create(NewEvent(), CancellationToken.None);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(nameof(EventsController.Details), redirect.ActionName);
            newId = Assert.IsType<int>(redirect.RouteValues!["id"]);
            Assert.Equal("Udalosť „Prednáška“ bola vytvorená.", controller.TempData[AppControllerBase.SuccessMessageKey]);
        }

        var saved = await QueryAsync(db => db.Events.SingleAsync(e => e.Id == newId));
        Assert.Equal(("Prednáška", 1, 1), (saved.Title, saved.CalendarId, saved.CategoryId));
    }

    [Fact]
    public async Task Create_EndBeforeStart_ReturnsViewWithFieldError_AndSavesNothing()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;
        var model = NewEvent();
        model.EndDate = model.StartDate.AddHours(-1);

        var result = await controller.Create(model, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(model, view.Model);
        Assert.NotEmpty(controller.ModelState[nameof(EventCreateViewModel.EndDate)]!.Errors);
        Assert.NotEmpty(model.AvailableCalendars); // dropdowns repopulated
        Assert.Equal(3, await QueryAsync(db => db.Events.CountAsync()));
    }

    [Fact]
    public async Task Create_InvalidModelState_RepopulatesLookupsWithoutSaving()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;
        controller.ModelState.AddModelError(nameof(EventCreateViewModel.Title), "Názov je povinný.");
        var model = NewEvent();

        var result = await controller.Create(model, CancellationToken.None);

        Assert.IsType<ViewResult>(result);
        Assert.NotEmpty(model.AvailableCalendars);
        Assert.Equal(3, await QueryAsync(db => db.Events.CountAsync()));
    }

    [Fact]
    public async Task Create_InReadOnlySharedCalendar_Forbids()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadOnly);
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Create(NewEvent(calendarId: 2), CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
        Assert.Equal(3, await QueryAsync(db => db.Events.CountAsync()));
    }

    [Fact]
    public async Task Create_InReadWriteSharedCalendar_Succeeds()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadWrite);
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Create(NewEvent(calendarId: 2), CancellationToken.None);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.True(await QueryAsync(db => db.Events.AnyAsync(e => e.CalendarId == 2 && e.Title == "Prednáška")));
    }

    // --- Edit ---

    [Fact]
    public async Task Edit_MismatchedId_ReturnsBadRequest()
    {
        var (controller, context) = CreateController();
        using var _ = context;

        Assert.IsType<BadRequestResult>(await controller.Edit(10, EditOf(11, 1, "X"), CancellationToken.None));
    }

    [Fact]
    public async Task Edit_Valid_UpdatesEvent()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            var result = await controller.Edit(10, EditOf(10, 1, "Nový názov"), CancellationToken.None);
            Assert.Equal(nameof(EventsController.Details), Assert.IsType<RedirectToActionResult>(result).ActionName);
        }

        Assert.Equal("Nový názov", await QueryAsync(db => db.Events.Where(e => e.Id == 10).Select(e => e.Title).SingleAsync()));
    }

    [Fact]
    public async Task Edit_ForeignEvent_ForbidsAndUnknownIsNotFound()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        Assert.IsType<ForbidResult>(await controller.Edit(11, EditOf(11, 2, "Hack"), CancellationToken.None));
        Assert.IsType<ForbidResult>(await controller.Edit(11, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.Edit(99, EditOf(99, 1, "X"), CancellationToken.None));
        Assert.Equal("Bobova porada", await QueryAsync(db => db.Events.Where(e => e.Id == 11).Select(e => e.Title).SingleAsync()));
    }

    [Fact]
    public async Task Edit_ReadWriteShare_MayEditEvent()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadWrite);
        var (controller, context) = CreateController();
        using (context)
        {
            Assert.IsType<RedirectToActionResult>(await controller.Edit(11, EditOf(11, 2, "Upravené"), CancellationToken.None));
        }

        Assert.Equal("Upravené", await QueryAsync(db => db.Events.Where(e => e.Id == 11).Select(e => e.Title).SingleAsync()));
    }

    // --- Delete ---

    [Fact]
    public async Task DeleteConfirmed_Owner_DeletesAndRedirectsToCalendar()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            var result = await controller.DeleteConfirmed(10, CancellationToken.None);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Calendars", redirect.ControllerName);
            Assert.Equal(1, redirect.RouteValues!["id"]);
        }

        Assert.False(await QueryAsync(db => db.Events.AnyAsync(e => e.Id == 10)));
    }

    [Fact]
    public async Task DeleteConfirmed_ReadOnlyShare_Forbids_AndUnknownIsNotFound()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadOnly);
        var (controller, context) = CreateController();
        using var _ = context;

        Assert.IsType<ForbidResult>(await controller.DeleteConfirmed(11, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.DeleteConfirmed(99, CancellationToken.None));
        Assert.True(await QueryAsync(db => db.Events.AnyAsync(e => e.Id == 11)));
    }

    [Fact]
    public async Task Delete_Get_ReadOnlyShare_Forbids()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadOnly);
        var (controller, context) = CreateController();
        using var _ = context;

        Assert.IsType<ForbidResult>(await controller.Delete(11, CancellationToken.None));
        Assert.IsType<ViewResult>(await controller.Delete(10, CancellationToken.None));
    }
}
