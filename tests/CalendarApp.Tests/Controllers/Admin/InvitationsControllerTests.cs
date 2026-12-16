namespace CalendarApp.Tests.Controllers.Admin;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Areas.Admin.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

/// <summary>Admin Area InvitationsController over the real AdminInvitationService, Unit of Work and SQL Server database.</summary>
public class InvitationsControllerTests : ServiceTestBase
{
    private (InvitationsController Controller, IDisposable Context) CreateController()
    {
        var context = Database.CreateContext();
        var controller = new InvitationsController(
            new AdminInvitationService(new ApplicationUnitOfWork(context), new FakeUserService(context), Clock),
            NullLogger<InvitationsController>.Instance);

        controller.WithUser(BobId, "bob@test.com", Roles.Manager);
        return (controller, context);
    }

    private Task ArrangeDataAsync() => ArrangeAsync(db =>
    {
        db.Calendars.Add(new Calendar { Id = 1, Name = "Hideout", Color = "#111111", OwnerId = AliceId });
        db.Events.AddRange(
            new Event { Id = 1, CalendarId = 1, Title = "Porada", StartDate = Now.AddDays(1), EndDate = Now.AddDays(1).AddHours(1), CreatedAt = Now, UpdatedAt = Now },
            new Event { Id = 2, CalendarId = 1, Title = "Party", StartDate = Now.AddDays(2), EndDate = Now.AddDays(2).AddHours(1), CreatedAt = Now, UpdatedAt = Now });
        db.Invitations.AddRange(
            new Invitation { Id = 1, EventId = 1, InvitedUserId = BobId, InvitedByUserId = AliceId, SentAt = Now.AddHours(-2) },
            new Invitation { Id = 2, EventId = 2, InvitedUserId = CarolId, InvitedByUserId = AliceId, SentAt = Now.AddHours(-1), Status = InvitationStatus.Accepted, RespondedAt = Now });
    });

    private static PagedViewModel<AdminInvitationViewModel> ListOf(IActionResult result)
        => Assert.IsType<PagedViewModel<AdminInvitationViewModel>>(Assert.IsType<ViewResult>(result).Model);

    [Fact]
    public async Task Index_ListsInvitationsOfAllUsers_FiltersByStatusEventAndSearch()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        Assert.Equal(2, ListOf(await controller.Index(new AdminListQuery(), CancellationToken.None)).TotalCount);
        Assert.Equal(1, Assert.Single(ListOf(await controller.Index(new AdminListQuery { Status = InvitationStatus.Pending }, CancellationToken.None)).Items).Id);
        Assert.Equal(2, Assert.Single(ListOf(await controller.Index(new AdminListQuery { EventId = 2 }, CancellationToken.None)).Items).Id);
        var searched = Assert.Single(ListOf(await controller.Index(new AdminListQuery { Search = "porad" }, CancellationToken.None)).Items);
        Assert.Equal(("Porada", "bob@test.com"), (searched.EventTitle, searched.InvitedUserEmail));
        Assert.Equal(2, ((IReadOnlyList<CalendarApp.Application.DTOs.LookupItemDto>)controller.ViewBag.Events).Count);
    }

    [Fact]
    public async Task Create_InvitesAsTheCalendarOwnerAndNotifiesTheInvitee()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            var result = await controller.Create(new AdminInvitationFormViewModel { EventId = 1, UserEmail = "carol@test.com", Message = " Come " }, CancellationToken.None);

            Assert.Equal(nameof(InvitationsController.Details), Assert.IsType<RedirectToActionResult>(result).ActionName);
        }

        var invitation = await QueryAsync(db => db.Invitations.SingleAsync(i => i.EventId == 1 && i.InvitedUserId == CarolId));
        Assert.Equal((AliceId, InvitationStatus.Pending, "Come"), (invitation.InvitedByUserId, invitation.Status, invitation.Message));
        var notification = await QueryAsync(db => db.Notifications.SingleAsync());
        Assert.Equal((CarolId, NotificationType.EventInvitation, 1), (notification.UserId, notification.Type, notification.EventId));
    }

    [Fact]
    public async Task Create_RejectsUnknownUserOwnerAndDuplicate_ReturningTheFormWithOptions()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        foreach (var email in new[] { "nobody@test.com", "alice@test.com", "bob@test.com" })
        {
            controller.ModelState.Clear();
            var result = await controller.Create(new AdminInvitationFormViewModel { EventId = 1, UserEmail = email }, CancellationToken.None);

            var model = Assert.IsType<AdminInvitationFormViewModel>(Assert.IsType<ViewResult>(result).Model);
            Assert.NotEmpty(controller.ModelState[nameof(AdminInvitationFormViewModel.UserEmail)]!.Errors);
            Assert.Equal(2, model.AvailableEvents.Count);
        }

        controller.ModelState.Clear();
        Assert.IsType<ViewResult>(await controller.Create(new AdminInvitationFormViewModel { EventId = 99, UserEmail = "carol@test.com" }, CancellationToken.None));
        Assert.NotEmpty(controller.ModelState[nameof(AdminInvitationFormViewModel.EventId)]!.Errors);
        Assert.Equal(2, await QueryAsync(db => db.Invitations.CountAsync()));
    }

    [Fact]
    public async Task Edit_ChangesStatusAndMessage_StatusChangeSetsRespondedAt()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            var form = new AdminInvitationFormViewModel { Id = 1, EventId = 1, UserEmail = "bob@test.com", Status = InvitationStatus.Declined, Message = "Pozn." };

            Assert.IsType<BadRequestResult>(await controller.Edit(2, form, CancellationToken.None));
            Assert.IsType<RedirectToActionResult>(await controller.Edit(1, form, CancellationToken.None));
            Assert.IsType<NotFoundResult>(await controller.Edit(99, new AdminInvitationFormViewModel { Id = 99 }, CancellationToken.None));
        }

        var invitation = await QueryAsync(db => db.Invitations.SingleAsync(i => i.Id == 1));
        Assert.Equal((InvitationStatus.Declined, "Pozn.", Now), (invitation.Status, invitation.Message, invitation.RespondedAt));
        Assert.Equal(BobId, invitation.InvitedUserId);
    }

    [Fact]
    public async Task DeleteConfirmed_RemovesTheInvitation_UnknownIsNotFound()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(1, CancellationToken.None));
            Assert.IsType<NotFoundResult>(await controller.DeleteConfirmed(1, CancellationToken.None));
        }

        Assert.Equal(2, (await QueryAsync(db => db.Invitations.SingleAsync())).Id);
    }
}
