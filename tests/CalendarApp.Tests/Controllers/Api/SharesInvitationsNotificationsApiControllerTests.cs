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

/// <summary>Shares, invitations, notifications and categories API controllers over the real services and SQLite database.</summary>
public class SharesInvitationsNotificationsApiControllerTests : ServiceTestBase
{
    private T Create<T>(Func<ApplicationUnitOfWork, FakeUserService, T> factory, string userId, out IDisposable context) where T : ControllerBase
    {
        var db = Database.CreateContext();
        context = db;
        return factory(new ApplicationUnitOfWork(db), new FakeUserService(db)).WithUser(userId, $"{userId}@test.com");
    }

    private SharesApiController Shares(string userId, out IDisposable context)
        => Create((uow, users) => new SharesApiController(new CalendarShareService(uow, users, Clock), NullLogger<SharesApiController>.Instance), userId, out context);

    private InvitationsApiController Invitations(string userId, out IDisposable context)
        => Create((uow, users) => new InvitationsApiController(new InvitationService(uow, users, Clock), NullLogger<InvitationsApiController>.Instance), userId, out context);

    private NotificationsApiController Notifications(string userId, out IDisposable context)
        => Create((uow, _) => new NotificationsApiController(new NotificationService(uow, Clock), NullLogger<NotificationsApiController>.Instance), userId, out context);

    private Task ArrangeDataAsync() => ArrangeAsync(db =>
    {
        db.Calendars.Add(new Calendar { Id = 1, Name = "Bob", Color = "#222222", OwnerId = BobId });
        db.Events.Add(new Event { Id = 1, CalendarId = 1, Title = "Party", StartDate = Now.AddDays(1), EndDate = Now.AddDays(1).AddHours(1), CreatedAt = Now, UpdatedAt = Now });
    });

    private static int Status(IActionResult result) => Assert.IsType<ObjectResult>(result).StatusCode!.Value;

    [Fact]
    public async Task Shares_ShareAcceptChangeAndRevoke_FollowTheAccessRules()
    {
        await ArrangeDataAsync();
        int shareId;

        var owner = Shares(BobId, out var ownerContext);
        using (ownerContext)
        {
            var created = Assert.IsType<CreatedAtActionResult>(await owner.Share(1, new ShareCalendarRequestDto { Email = "alice@test.com", AccessLevel = ShareAccessLevel.ReadWrite }, CancellationToken.None));
            shareId = (int)created.Value!.GetType().GetProperty("id")!.GetValue(created.Value)!;

            var duplicate = await owner.Share(1, new ShareCalendarRequestDto { Email = "alice@test.com" }, CancellationToken.None);
            Assert.IsType<ValidationProblemDetails>(Assert.IsType<ObjectResult>(duplicate).Value);
            var listed = Assert.IsAssignableFrom<IReadOnlyList<CalendarShareViewModel>>(Assert.IsType<OkObjectResult>(await owner.GetForCalendar(1, CancellationToken.None)).Value);
            Assert.False(Assert.Single(listed).IsAccepted);
        }

        var invitee = Shares(AliceId, out var inviteeContext);
        using (inviteeContext)
        {
            Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<CalendarShareViewModel>>(Assert.IsType<OkObjectResult>((await invitee.GetPending(CancellationToken.None)).Result).Value));
            Assert.Equal(403, Status(await invitee.GetForCalendar(1, CancellationToken.None)));
            Assert.Equal(403, Status(await invitee.UpdateAccessLevel(shareId, new UpdateShareRequestDto { AccessLevel = ShareAccessLevel.Manage }, CancellationToken.None)));
            Assert.IsType<NoContentResult>(await invitee.Accept(shareId, CancellationToken.None));
        }

        Assert.True((await QueryAsync(db => db.CalendarShares.SingleAsync())).IsAccepted);

        var again = Shares(BobId, out var againContext);
        using (againContext)
        {
            Assert.IsType<NoContentResult>(await again.UpdateAccessLevel(shareId, new UpdateShareRequestDto { AccessLevel = ShareAccessLevel.ReadOnly }, CancellationToken.None));
            Assert.Equal(404, Status(await again.UpdateAccessLevel(99, new UpdateShareRequestDto(), CancellationToken.None)));
            Assert.IsType<NoContentResult>(await again.Revoke(shareId, CancellationToken.None));
        }

        Assert.Empty(await QueryAsync(db => db.CalendarShares.ToListAsync()));
    }

    [Fact]
    public async Task Shares_RecipientCanLeaveASharedCalendar()
    {
        await ArrangeDataAsync();
        await ArrangeAsync(db => db.CalendarShares.Add(new CalendarShare { Id = 1, CalendarId = 1, SharedWithUserId = AliceId, SharedAt = Now, IsAccepted = true }));
        var controller = Shares(AliceId, out var context);
        using (context)
        {
            Assert.IsType<NoContentResult>(await controller.Revoke(1, CancellationToken.None));
        }

        Assert.Empty(await QueryAsync(db => db.CalendarShares.ToListAsync()));
    }

    [Fact]
    public async Task Shares_Decline_RemovesThePendingShare()
    {
        await ArrangeDataAsync();
        await ArrangeAsync(db => db.CalendarShares.Add(new CalendarShare { Id = 1, CalendarId = 1, SharedWithUserId = AliceId, SharedAt = Now }));
        var controller = Shares(AliceId, out var context);
        using var _ = context;

        Assert.IsType<NoContentResult>(await controller.Decline(1, CancellationToken.None));
        Assert.Equal(404, Status(await controller.Decline(1, CancellationToken.None)));
    }

    [Fact]
    public async Task Invitations_InviteRespondAndCancel()
    {
        await ArrangeDataAsync();

        var organizer = Invitations(BobId, out var organizerContext);
        using (organizerContext)
        {
            Assert.IsType<CreatedAtActionResult>(await organizer.Invite(1, new InviteUserRequestDto { Email = "carol@test.com", Message = "Come" }, CancellationToken.None));
            Assert.IsType<ValidationProblemDetails>(Assert.IsType<ObjectResult>(await organizer.Invite(1, new InviteUserRequestDto { Email = "nobody@test.com" }, CancellationToken.None)).Value);
            Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<InvitationViewModel>>(Assert.IsType<OkObjectResult>(await organizer.GetForEvent(1, CancellationToken.None)).Value));
        }

        var guest = Invitations(CarolId, out var guestContext);
        int invitationId;
        using (guestContext)
        {
            var mine = Assert.IsAssignableFrom<IReadOnlyList<InvitationViewModel>>(Assert.IsType<OkObjectResult>((await guest.GetMine(pendingOnly: true, CancellationToken.None)).Result).Value);
            invitationId = Assert.Single(mine).Id;

            Assert.Equal(403, Status(await guest.GetForEvent(1, CancellationToken.None)));
            Assert.IsType<NoContentResult>(await guest.Respond(invitationId, new RespondInvitationRequestDto { Response = InvitationStatus.Accepted }, CancellationToken.None));
            Assert.IsType<ValidationProblemDetails>(Assert.IsType<ObjectResult>(await guest.Respond(invitationId, new RespondInvitationRequestDto { Response = InvitationStatus.Pending }, CancellationToken.None)).Value);
            Assert.Equal(403, Status(await guest.Cancel(invitationId, CancellationToken.None)));
        }

        Assert.Equal(InvitationStatus.Accepted, (await QueryAsync(db => db.Invitations.SingleAsync())).Status);

        var organizerAgain = Invitations(BobId, out var againContext);
        using (againContext)
        {
            Assert.IsType<NoContentResult>(await organizerAgain.Cancel(invitationId, CancellationToken.None));
        }

        Assert.Empty(await QueryAsync(db => db.Invitations.ToListAsync()));
    }

    [Fact]
    public async Task Notifications_ListReadAndDelete_OnlyForTheCurrentUser()
    {
        await ArrangeAsync(db => db.Notifications.AddRange(
            new Notification { Id = 1, UserId = AliceId, Message = "Alice 1", CreatedAt = Now },
            new Notification { Id = 2, UserId = AliceId, Message = "Alice 2", CreatedAt = Now.AddMinutes(1) },
            new Notification { Id = 3, UserId = BobId, Message = "Bob", CreatedAt = Now }));
        var controller = Notifications(AliceId, out var context);
        using var _ = context;

        Assert.Equal(2, Assert.IsAssignableFrom<IReadOnlyList<NotificationViewModel>>(Assert.IsType<OkObjectResult>((await controller.GetAll(CancellationToken.None)).Result).Value).Count);
        Assert.Equal(2, Assert.IsType<OkObjectResult>((await controller.GetUnreadCount(CancellationToken.None)).Result).Value);

        Assert.IsType<NoContentResult>(await controller.MarkAsRead(1, CancellationToken.None));
        Assert.Equal(403, Status(await controller.MarkAsRead(3, CancellationToken.None)));
        Assert.Equal(404, Status(await controller.MarkAsRead(99, CancellationToken.None)));
        Assert.Equal(1, Assert.IsType<OkObjectResult>((await controller.GetUnreadCount(CancellationToken.None)).Result).Value);

        Assert.IsType<NoContentResult>(await controller.MarkAllAsRead(CancellationToken.None));
        Assert.Equal(0, Assert.IsType<OkObjectResult>((await controller.GetUnreadCount(CancellationToken.None)).Result).Value);
        Assert.False((await QueryAsync(db => db.Notifications.SingleAsync(n => n.Id == 3))).IsRead);

        Assert.IsType<NoContentResult>(await controller.Delete(2, CancellationToken.None));
        Assert.Equal(403, Status(await controller.Delete(3, CancellationToken.None)));
    }

    [Fact]
    public async Task Categories_AreReadOnlyAndReturnedForEveryUser()
    {
        await ArrangeAsync(db => db.Categories.Add(new Category { Id = 1, Name = "Sport", Color = "#00ff00" }));
        var context = Database.CreateContext();
        using var _ = context;
        var controller = new CategoriesApiController(new CategoryService(new ApplicationUnitOfWork(context))).WithUser(AliceId, "alice@test.com");

        var all = Assert.IsAssignableFrom<IReadOnlyList<CategoryViewModel>>(Assert.IsType<OkObjectResult>((await controller.GetAll(CancellationToken.None)).Result).Value);
        Assert.Equal("Sport", Assert.Single(all).Name);
        Assert.Equal("Sport", Assert.IsType<CategoryViewModel>(Assert.IsType<OkObjectResult>(await controller.GetById(1, CancellationToken.None)).Value).Name);
        Assert.Equal(404, Status(await controller.GetById(99, CancellationToken.None)));
    }
}
