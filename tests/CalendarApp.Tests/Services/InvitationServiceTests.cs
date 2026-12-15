namespace CalendarApp.Tests.Services;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

public class InvitationServiceTests : ServiceTestBase
{
    private static readonly DateTime Start = new(2026, 12, 20, 18, 0, 0);

    private Task ArrangeEventAsync() => ArrangeAsync(db =>
    {
        db.Calendars.Add(new Calendar { Id = 1, Name = "Alice", Color = "#111111", OwnerId = AliceId });
        db.Events.Add(new Event { Id = 7, Title = "Pool Party on Starfish Island", CalendarId = 1, StartDate = Start, EndDate = Start.AddHours(4) });
    });

    [Fact]
    public async Task InviteAsync_CreatesPendingInvitationAndNotificationForInvitee()
    {
        await ArrangeEventAsync();

        using (var services = CreateServices())
        {
            var result = await services.Invitations.InviteAsync(
                new InviteUserViewModel { EventId = 7, Email = "bob@test.com", Message = "Come!" }, AliceId);
            Assert.True(result.Succeeded);
        }

        var invitation = await QueryAsync(db => db.Invitations.SingleAsync());
        Assert.Equal(BobId, invitation.InvitedUserId);
        Assert.Equal(AliceId, invitation.InvitedByUserId);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);
        Assert.Equal("Come!", invitation.Message);

        var notification = await QueryAsync(db => db.Notifications.SingleAsync());
        Assert.Equal(BobId, notification.UserId);
        Assert.Equal(NotificationType.EventInvitation, notification.Type);
        Assert.Equal(7, notification.EventId);
        Assert.Contains("Pool Party on Starfish Island", notification.Message);
    }

    [Fact]
    public async Task InviteAsync_SameUserTwice_IsInvalid()
    {
        await ArrangeEventAsync();

        using var services = CreateServices();
        var model = new InviteUserViewModel { EventId = 7, Email = "bob@test.com" };
        Assert.True((await services.Invitations.InviteAsync(model, AliceId)).Succeeded);

        var second = await services.Invitations.InviteAsync(model, AliceId);
        Assert.Equal(ServiceResultStatus.Invalid, second.Status);
    }

    [Fact]
    public async Task InviteAsync_WithoutWriteAccess_IsForbidden()
    {
        await ArrangeEventAsync();

        using var services = CreateServices();
        var result = await services.Invitations.InviteAsync(new InviteUserViewModel { EventId = 7, Email = "carol@test.com" }, BobId);

        Assert.Equal(ServiceResultStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task RespondAsync_ByInvitee_UpdatesStatusAndNotifiesInviter()
    {
        await ArrangeEventAsync();
        await ArrangeAsync(db => db.Invitations.Add(
            new Invitation { Id = 3, EventId = 7, InvitedUserId = BobId, InvitedByUserId = AliceId }));

        using (var services = CreateServices())
        {
            Assert.True((await services.Invitations.RespondAsync(3, InvitationStatus.Accepted, BobId)).Succeeded);
        }

        var invitation = await QueryAsync(db => db.Invitations.SingleAsync());
        Assert.Equal(InvitationStatus.Accepted, invitation.Status);
        Assert.Equal(Now, invitation.RespondedAt);

        var notification = await QueryAsync(db => db.Notifications.SingleAsync());
        Assert.Equal(AliceId, notification.UserId);
        Assert.Equal(NotificationType.InvitationResponse, notification.Type);
        Assert.Contains("Bob Kovac accepted the invitation", notification.Message);
    }

    [Fact]
    public async Task RespondAsync_ByOtherUserOrWithPending_IsRejected()
    {
        await ArrangeEventAsync();
        await ArrangeAsync(db => db.Invitations.Add(
            new Invitation { Id = 3, EventId = 7, InvitedUserId = BobId, InvitedByUserId = AliceId }));

        using var services = CreateServices();

        Assert.Equal(ServiceResultStatus.Forbidden, (await services.Invitations.RespondAsync(3, InvitationStatus.Accepted, CarolId)).Status);
        Assert.Equal(ServiceResultStatus.Invalid, (await services.Invitations.RespondAsync(3, InvitationStatus.Pending, BobId)).Status);
    }

    [Fact]
    public async Task InvitedUser_CanSeeEventDetail()
    {
        await ArrangeEventAsync();
        await ArrangeAsync(db => db.Invitations.Add(
            new Invitation { Id = 3, EventId = 7, InvitedUserId = BobId, InvitedByUserId = AliceId }));

        using var services = CreateServices();
        var detail = await services.Events.GetDetailAsync(7, BobId);

        Assert.True(detail.Succeeded);
        Assert.False(detail.Value!.CanEdit);
        Assert.Equal("Bob Kovac", Assert.Single(detail.Value.Invitations).InvitedUserName);
        Assert.Equal(ServiceResultStatus.Forbidden, (await services.Events.GetDetailAsync(7, CarolId)).Status);
    }
}
