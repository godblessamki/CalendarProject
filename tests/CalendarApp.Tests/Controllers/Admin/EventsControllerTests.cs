namespace CalendarApp.Tests.Controllers.Admin;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Areas.Admin.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

/// <summary>Admin Area EventsController over the real AdminEventService, Unit of Work and SQL Server database.</summary>
public class EventsControllerTests : ServiceTestBase
{
    private static readonly DateTime Start = new(2026, 12, 20, 18, 0, 0);

    private (EventsController Controller, IDisposable Context) CreateController()
    {
        var context = Database.CreateContext();
        var controller = new EventsController(
            new AdminEventService(new ApplicationUnitOfWork(context), new FakeUserService(context), Clock),
            NullLogger<EventsController>.Instance);

        controller.WithUser(BobId, "bob@test.com", Roles.Manager);
        return (controller, context);
    }

    private Task ArrangeDataAsync() => ArrangeAsync(db =>
    {
        db.Calendars.AddRange(
            new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId },
            new Calendar { Id = 2, Name = "Carol", Color = "#222222", OwnerId = CarolId });
        db.Categories.Add(new Category { Id = 1, Name = "Sport", Color = "#ff8800" });
        db.Events.AddRange(
            new Event { Id = 1, Title = "Football", CalendarId = 1, CategoryId = 1, StartDate = Start, EndDate = Start.AddHours(2) },
            new Event { Id = 2, Title = "Obed", CalendarId = 2, StartDate = Start.AddDays(1), EndDate = Start.AddDays(1).AddHours(1) });
    });

    private static EventCreateViewModel NewEvent(int calendarId = 2) => new()
    {
        Title = "New", StartDate = Start, EndDate = Start.AddHours(1), CalendarId = calendarId
    };

    [Fact]
    public async Task Index_ListsEventsOfAllUsers_WithFilterOptions()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Index(new AdminListQuery { CalendarId = 2 }, CancellationToken.None);

        var model = Assert.IsType<AdminEventListViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Obed", Assert.Single(model.Page.Items).Title);
        Assert.Equal(["Alice", "Carol"], model.Calendars.Select(c => c.Name));
        Assert.Single(model.Categories);
        Assert.Equal(2, model.CalendarId);
    }

    [Fact]
    public async Task Details_AnyEvent_ReturnsView_UnknownIsNotFound()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        // Bob has no access to Alice's calendar, yet the admin area shows it.
        Assert.Equal("Football", Assert.IsType<EventViewModel>(Assert.IsType<ViewResult>(await controller.Details(1, CancellationToken.None)).Model).Title);
        Assert.IsType<NotFoundResult>(await controller.Details(99, CancellationToken.None));
    }

    [Fact]
    public async Task Create_Get_OffersAllCalendars()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var model = Assert.IsType<EventCreateViewModel>(Assert.IsType<ViewResult>(await controller.Create(2, CancellationToken.None)).Model);

        Assert.Equal(2, model.CalendarId);
        Assert.Equal(2, model.AvailableCalendars.Count);
    }

    [Fact]
    public async Task Create_Valid_SavesInForeignCalendarAndRedirectsToDetails()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        int id;
        using (context)
        {
            var result = await controller.Create(NewEvent(calendarId: 1), CancellationToken.None);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(nameof(EventsController.Details), redirect.ActionName);
            id = Assert.IsType<int>(redirect.RouteValues!["id"]);
            Assert.Equal("Event “New” was created.", controller.TempData[AdminControllerBase.SuccessMessageKey]);
        }

        Assert.Equal(1, await QueryAsync(db => db.Events.Where(e => e.Id == id).Select(e => e.CalendarId).SingleAsync()));
    }

    [Fact]
    public async Task Create_EndBeforeStart_ReturnsViewWithFieldErrorAndRepopulatedLookups()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;
        var model = NewEvent();
        model.EndDate = model.StartDate.AddMinutes(-5);

        var result = await controller.Create(model, CancellationToken.None);

        Assert.Same(model, Assert.IsType<ViewResult>(result).Model);
        Assert.NotEmpty(controller.ModelState[nameof(EventCreateViewModel.EndDate)]!.Errors);
        Assert.Equal(2, model.AvailableCalendars.Count);
        Assert.Equal(2, await QueryAsync(db => db.Events.CountAsync()));
    }

    [Fact]
    public async Task Create_InvalidModelState_RepopulatesLookupsWithoutCallingTheService()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;
        controller.ModelState.AddModelError(nameof(EventCreateViewModel.Title), "The name is required.");
        var model = NewEvent();

        Assert.IsType<ViewResult>(await controller.Create(model, CancellationToken.None));
        Assert.NotEmpty(model.AvailableCategories);
        Assert.Equal(2, await QueryAsync(db => db.Events.CountAsync()));
    }

    [Fact]
    public async Task Edit_MismatchedIdIsBadRequest_UnknownIsNotFound_ValidUpdates()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            EventEditViewModel Edit(int id, string title) => new() { Id = id, Title = title, StartDate = Start, EndDate = Start.AddHours(1), CalendarId = 1 };

            Assert.IsType<BadRequestResult>(await controller.Edit(1, Edit(2, "X"), CancellationToken.None));
            Assert.IsType<NotFoundResult>(await controller.Edit(99, Edit(99, "X"), CancellationToken.None));
            Assert.IsType<RedirectToActionResult>(await controller.Edit(2, Edit(2, "Dinner"), CancellationToken.None));
        }

        var ev = await QueryAsync(db => db.Events.SingleAsync(e => e.Id == 2));
        Assert.Equal(("Dinner", 1), (ev.Title, ev.CalendarId));
    }

    [Fact]
    public async Task DeleteConfirmed_RemovesAnyEvent_AndRedirectsToList()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            Assert.Equal(nameof(EventsController.Index), Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(1, CancellationToken.None)).ActionName);
            Assert.IsType<NotFoundResult>(await controller.DeleteConfirmed(1, CancellationToken.None));
        }

        Assert.False(await QueryAsync(db => db.Events.AnyAsync(e => e.Id == 1)));
    }
}
