namespace CalendarApp.Tests.Controllers;

using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

/// <summary>InvitationsController over the real InvitationService, Unit of Work and SQL Server database.</summary>
public class InvitationsControllerTests : ServiceTestBase
{
    private static readonly DateTime Start = new(2026, 12, 20, 18, 0, 0);

    private (InvitationsController Controller, IDisposable Context) CreateController(string userId)
    {
        var context = Database.CreateContext();
        var controller = new InvitationsController(
            new InvitationService(new ApplicationUnitOfWork(context), new FakeUserService(context), Clock),
            NullLogger<InvitationsController>.Instance);

        controller.WithUser(userId, $"{userId}@test.com");
        controller.Url = new FakeUrlHelper(controller.ControllerContext);
        return (controller, context);
    }

    /// <summary>Alice owns calendar 1 with event 10; Bob has the given access to it (optional); invitation 7 invites Carol.</summary>
    private Task ArrangeDataAsync(ShareAccessLevel? bobLevel = null, bool inviteCarol = false) => ArrangeAsync(db =>
    {
        db.Calendars.Add(new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId });
        db.Events.Add(new Event { Id = 10, Title = "Dinner", CalendarId = 1, StartDate = Start, EndDate = Start.AddHours(2) });
        if (bobLevel is ShareAccessLevel level)
        {
            db.CalendarShares.Add(new CalendarShare { CalendarId = 1, SharedWithUserId = BobId, AccessLevel = level, IsAccepted = true });
        }

        if (inviteCarol)
        {
            db.Invitations.Add(new Invitation { Id = 7, EventId = 10, InvitedUserId = CarolId, InvitedByUserId = AliceId, SentAt = Now });
        }
    });

    // --- Index ---

    [Fact]
    public async Task Index_ListsOnlyOwnInvitations()
    {
        await ArrangeDataAsync(inviteCarol: true);
        var (carol, carolContext) = CreateController(CarolId);
        var (bob, bobContext) = CreateController(BobId);
        using var _ = carolContext;
        using var __ = bobContext;

        var mine = Assert.IsAssignableFrom<IReadOnlyList<InvitationViewModel>>(Assert.IsType<ViewResult>(await carol.Index(CancellationToken.None)).Model);
        var others = Assert.IsAssignableFrom<IReadOnlyList<InvitationViewModel>>(Assert.IsType<ViewResult>(await bob.Index(CancellationToken.None)).Model);

        Assert.Equal("Dinner", Assert.Single(mine).EventTitle);
        Assert.Empty(others);
    }

    // --- Create ---

    [Fact]
    public async Task Create_Get_RequiresWriteAccess()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadOnly);
        var (bob, bobContext) = CreateController(BobId);
        var (alice, aliceContext) = CreateController(AliceId);
        using var _ = bobContext;
        using var __ = aliceContext;

        Assert.IsType<ForbidResult>(await bob.Create(10, CancellationToken.None));
        Assert.Equal("Dinner", Assert.IsType<InviteUserViewModel>(Assert.IsType<ViewResult>(await alice.Create(10, CancellationToken.None)).Model).EventTitle);
        Assert.IsType<NotFoundResult>(await alice.Create(99, CancellationToken.None));
    }

    [Fact]
    public async Task Create_Valid_SavesInvitationAndNotifiesInvitee()
    {
        await ArrangeDataAsync();
        var (controller, context) = CreateController(AliceId);
        using (context)
        {
            var result = await controller.Create(new InviteUserViewModel { EventId = 10, Email = "carol@test.com", Message = "Come!" }, CancellationToken.None);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(("Details", "Events"), (redirect.ActionName, redirect.ControllerName));
        }

        var invitation = await QueryAsync(db => db.Invitations.SingleAsync());
        Assert.Equal((CarolId, InvitationStatus.Pending, "Come!"), (invitation.InvitedUserId, invitation.Status, invitation.Message));
        Assert.Equal(NotificationType.EventInvitation, await QueryAsync(db => db.Notifications.Where(n => n.UserId == CarolId).Select(n => n.Type).SingleAsync()));
    }

    [Fact]
    public async Task Create_InviteSelfOrDuplicate_ReturnsViewWithFieldError()
    {
        await ArrangeDataAsync(inviteCarol: true);
        var (controller, context) = CreateController(AliceId);
        using var _ = context;

        var self = new InviteUserViewModel { EventId = 10, Email = "alice@test.com" };
        var duplicate = new InviteUserViewModel { EventId = 10, Email = "carol@test.com" };

        Assert.Same(self, Assert.IsType<ViewResult>(await controller.Create(self, CancellationToken.None)).Model);
        Assert.Same(duplicate, Assert.IsType<ViewResult>(await controller.Create(duplicate, CancellationToken.None)).Model);
        Assert.Equal("Dinner", self.EventTitle);
        Assert.NotEmpty(controller.ModelState[nameof(InviteUserViewModel.Email)]!.Errors);
        Assert.Equal(1, await QueryAsync(db => db.Invitations.CountAsync()));
    }

    [Fact]
    public async Task Create_ReadOnlyShare_Forbids()
    {
        await ArrangeDataAsync(ShareAccessLevel.ReadOnly);
        var (controller, context) = CreateController(BobId);
        using var _ = context;

        Assert.IsType<ForbidResult>(await controller.Create(new InviteUserViewModel { EventId = 10, Email = "carol@test.com" }, CancellationToken.None));
        Assert.False(await QueryAsync(db => db.Invitations.AnyAsync()));
    }

    // --- Respond ---

    [Fact]
    public async Task Respond_Invitee_UpdatesStatusAndNotifiesInviter()
    {
        await ArrangeDataAsync(inviteCarol: true);
        var (controller, context) = CreateController(CarolId);
        using (context)
        {
            var result = await controller.Respond(7, InvitationStatus.Accepted, null, CancellationToken.None);

            Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(result).ActionName);
        }

        var invitation = await QueryAsync(db => db.Invitations.SingleAsync());
        Assert.Equal(InvitationStatus.Accepted, invitation.Status);
        Assert.NotNull(invitation.RespondedAt);
        Assert.Equal(NotificationType.InvitationResponse, await QueryAsync(db => db.Notifications.Where(n => n.UserId == AliceId).Select(n => n.Type).SingleAsync()));
    }

    [Fact]
    public async Task Respond_NotTheInvitee_Forbids_AndPendingIsNotAnAnswer()
    {
        await ArrangeDataAsync(inviteCarol: true);
        var (bob, bobContext) = CreateController(BobId);
        var (carol, carolContext) = CreateController(CarolId);
        using var _ = bobContext;
        using var __ = carolContext;

        Assert.IsType<ForbidResult>(await bob.Respond(7, InvitationStatus.Accepted, null, CancellationToken.None));
        Assert.IsType<BadRequestResult>(await carol.Respond(7, InvitationStatus.Pending, null, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await carol.Respond(99, InvitationStatus.Accepted, null, CancellationToken.None));
        Assert.Equal(InvitationStatus.Pending, await QueryAsync(db => db.Invitations.Select(i => i.Status).SingleAsync()));
    }

    [Fact]
    public async Task Respond_LocalReturnUrlIsFollowed_ExternalOneIgnored()
    {
        await ArrangeDataAsync(inviteCarol: true);
        var (controller, context) = CreateController(CarolId);
        using var _ = context;

        var local = await controller.Respond(7, InvitationStatus.Tentative, "/Events/Details/10", CancellationToken.None);
        var external = await controller.Respond(7, InvitationStatus.Declined, "https://evil.example/", CancellationToken.None);

        Assert.Equal("/Events/Details/10", Assert.IsType<LocalRedirectResult>(local).Url);
        Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(external).ActionName);
    }

    // --- Cancel ---

    [Fact]
    public async Task Cancel_InviterDeletes_OutsiderForbidden()
    {
        await ArrangeDataAsync(inviteCarol: true);
        var (bob, bobContext) = CreateController(BobId);
        var (alice, aliceContext) = CreateController(AliceId);
        using var _ = bobContext;
        using var __ = aliceContext;

        Assert.IsType<ForbidResult>(await bob.Cancel(7, 10, CancellationToken.None));
        Assert.True(await QueryAsync(db => db.Invitations.AnyAsync()));

        var redirect = Assert.IsType<RedirectToActionResult>(await alice.Cancel(7, 10, CancellationToken.None));

        Assert.Equal(("Details", "Events"), (redirect.ActionName, redirect.ControllerName));
        Assert.False(await QueryAsync(db => db.Invitations.AnyAsync()));
    }

    /// <summary>A URL helper that only knows <see cref="IsLocalUrl"/>; the controller needs nothing else from it.</summary>
    private sealed class FakeUrlHelper(ActionContext context) : IUrlHelper
    {
        public ActionContext ActionContext { get; } = context;

        public string? Action(UrlActionContext actionContext) => null;

        public string? Content(string? contentPath) => contentPath;

        // Same rule as the framework: an absolute path on this host, not "//host" or "/\host".
        public bool IsLocalUrl(string? url) =>
            !string.IsNullOrEmpty(url) && url[0] == '/' && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));

        public string? Link(string? routeName, object? values) => null;

        public string? RouteUrl(UrlRouteContext routeContext) => null;
    }
}
