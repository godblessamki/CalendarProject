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

/// <summary>Admin Area CalendarsController over the real AdminCalendarService, Unit of Work and SQL Server database.</summary>
public class CalendarsControllerTests : ServiceTestBase
{
    private (CalendarsController Controller, IDisposable Context) CreateController()
    {
        var context = Database.CreateContext();
        var controller = new CalendarsController(
            new AdminCalendarService(new ApplicationUnitOfWork(context), new FakeUserService(context), Clock),
            NullLogger<CalendarsController>.Instance);

        controller.WithUser(BobId, "bob@test.com", Roles.Manager);
        return (controller, context);
    }

    private Task ArrangeDataAsync() => ArrangeAsync(db => db.Calendars.AddRange(
        new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId },
        new Calendar { Id = 2, Name = "Carol", Color = "#222222", OwnerId = CarolId }));

    [Fact]
    public async Task Index_ListsAllCalendarsAndFiltersByOwner()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var all = Assert.IsType<PagedViewModel<AdminCalendarListItemViewModel>>(Assert.IsType<ViewResult>(await controller.Index(new AdminListQuery(), CancellationToken.None)).Model);
        var carols = Assert.IsType<PagedViewModel<AdminCalendarListItemViewModel>>(Assert.IsType<ViewResult>(await controller.Index(new AdminListQuery { UserId = CarolId }, CancellationToken.None)).Model);

        Assert.Equal(2, all.TotalCount);
        Assert.Equal("Carol", Assert.Single(carols.Items).Name);
    }

    [Fact]
    public async Task Create_ForAnotherUser_SavesAndRedirectsToDetails()
    {
        var (controller, context) = CreateController();
        using (context)
        {
            var result = await controller.Create(new AdminCalendarFormViewModel { Name = "School", Color = "#abcdef", OwnerEmail = "carol@test.com" }, CancellationToken.None);

            Assert.Equal(nameof(CalendarsController.Details), Assert.IsType<RedirectToActionResult>(result).ActionName);
        }

        Assert.Equal(CarolId, await QueryAsync(db => db.Calendars.Select(c => c.OwnerId).SingleAsync()));
    }

    [Fact]
    public async Task Create_UnknownOwner_ReturnsViewWithFieldError()
    {
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Create(new AdminCalendarFormViewModel { Name = "X", Color = "#abcdef", OwnerEmail = "nobody@test.com" }, CancellationToken.None);

        Assert.IsType<ViewResult>(result);
        Assert.NotEmpty(controller.ModelState[nameof(AdminCalendarFormViewModel.OwnerEmail)]!.Errors);
        Assert.False(await QueryAsync(db => db.Calendars.AnyAsync()));
    }

    [Fact]
    public async Task Edit_TransfersOwnership_MismatchedIdIsBadRequest_UnknownIsNotFound()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            AdminCalendarFormViewModel Form(int id) => new() { Id = id, Name = "Transferred", Color = "#00ff00", OwnerEmail = "bob@test.com" };

            Assert.IsType<BadRequestResult>(await controller.Edit(1, Form(2), CancellationToken.None));
            Assert.IsType<NotFoundResult>(await controller.Edit(99, Form(99), CancellationToken.None));
            Assert.IsType<RedirectToActionResult>(await controller.Edit(1, Form(1), CancellationToken.None));
        }

        var calendar = await QueryAsync(db => db.Calendars.SingleAsync(c => c.Id == 1));
        Assert.Equal(("Transferred", BobId), (calendar.Name, calendar.OwnerId));
    }

    [Fact]
    public async Task DeleteConfirmed_RemovesAnyCalendar()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            Assert.Equal(nameof(CalendarsController.Index), Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(2, CancellationToken.None)).ActionName);
            Assert.IsType<NotFoundResult>(await controller.DeleteConfirmed(2, CancellationToken.None));
        }

        Assert.Equal(["Alice"], await QueryAsync(db => db.Calendars.Select(c => c.Name).ToListAsync()));
    }
}
