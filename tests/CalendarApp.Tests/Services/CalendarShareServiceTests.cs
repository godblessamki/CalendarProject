namespace CalendarApp.Tests.Services;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;
using CalendarApp.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

public class CalendarShareServiceTests : ServiceTestBase
{
    private Task ArrangeAliceCalendarAsync() =>
        ArrangeAsync(db => db.Calendars.Add(new Calendar { Id = 1, Name = "Rodina", Color = "#111111", OwnerId = AliceId }));

    [Fact]
    public async Task ShareAsync_CreatesPendingShareAndNotificationForRecipient()
    {
        await ArrangeAliceCalendarAsync();

        using (var services = CreateServices())
        {
            var result = await services.Shares.ShareAsync(
                new ShareCalendarViewModel { CalendarId = 1, Email = "bob@test.sk", AccessLevel = ShareAccessLevel.ReadWrite }, AliceId);
            Assert.True(result.Succeeded);
        }

        var share = await QueryAsync(db => db.CalendarShares.SingleAsync());
        Assert.Equal(BobId, share.SharedWithUserId);
        Assert.Equal(ShareAccessLevel.ReadWrite, share.AccessLevel);
        Assert.False(share.IsAccepted);

        var notification = await QueryAsync(db => db.Notifications.SingleAsync());
        Assert.Equal(BobId, notification.UserId);
        Assert.Equal(NotificationType.CalendarShared, notification.Type);
        Assert.Contains("Alice Nováková", notification.Message);
        Assert.Contains("Rodina", notification.Message);
    }

    [Theory]
    [InlineData("nobody@test.sk", "Používateľ s týmto e-mailom neexistuje.")]
    [InlineData("alice@test.sk", "Kalendár nemožno zdieľať s jeho vlastníkom.")]
    public async Task ShareAsync_InvalidRecipient_ReturnsFieldErrorAndSavesNothing(string email, string message)
    {
        await ArrangeAliceCalendarAsync();

        using (var services = CreateServices())
        {
            var result = await services.Shares.ShareAsync(new ShareCalendarViewModel { CalendarId = 1, Email = email }, AliceId);

            Assert.Equal(ServiceResultStatus.Invalid, result.Status);
            var error = Assert.Single(result.Errors);
            Assert.Equal(nameof(ShareCalendarViewModel.Email), error.Field);
            Assert.Equal(message, error.Message);
        }

        Assert.False(await QueryAsync(db => db.CalendarShares.AnyAsync()));
        Assert.False(await QueryAsync(db => db.Notifications.AnyAsync()));
    }

    [Fact]
    public async Task ShareAsync_ManageLevelByNonOwnerManager_IsForbidden()
    {
        await ArrangeAliceCalendarAsync();
        await ArrangeAsync(db => db.CalendarShares.Add(
            new CalendarShare { CalendarId = 1, SharedWithUserId = BobId, AccessLevel = ShareAccessLevel.Manage, IsAccepted = true }));

        using var services = CreateServices();
        var manage = await services.Shares.ShareAsync(
            new ShareCalendarViewModel { CalendarId = 1, Email = "carol@test.sk", AccessLevel = ShareAccessLevel.Manage }, BobId);
        var readOnly = await services.Shares.ShareAsync(
            new ShareCalendarViewModel { CalendarId = 1, Email = "carol@test.sk", AccessLevel = ShareAccessLevel.ReadOnly }, BobId);

        Assert.Equal(ServiceResultStatus.Forbidden, manage.Status);
        Assert.True(readOnly.Succeeded);
    }

    [Fact]
    public async Task AcceptAsync_OnlyRecipientCanAccept_ThenCalendarIsListed()
    {
        await ArrangeAliceCalendarAsync();
        await ArrangeAsync(db => db.CalendarShares.Add(
            new CalendarShare { Id = 5, CalendarId = 1, SharedWithUserId = BobId, AccessLevel = ShareAccessLevel.ReadOnly }));

        using (var services = CreateServices())
        {
            Assert.Equal(ServiceResultStatus.Forbidden, (await services.Shares.AcceptAsync(5, CarolId)).Status);
            Assert.Single(await services.Shares.GetPendingSharesAsync(BobId));
            Assert.Empty(await services.Calendars.GetCalendarsForUserAsync(BobId));

            Assert.True((await services.Shares.AcceptAsync(5, BobId)).Succeeded);
        }

        using (var services = CreateServices())
        {
            Assert.Empty(await services.Shares.GetPendingSharesAsync(BobId));
            var calendar = Assert.Single(await services.Calendars.GetCalendarsForUserAsync(BobId));
            Assert.Equal("Rodina", calendar.Name);
            Assert.Equal(CalendarAccess.Read, calendar.Access);
        }
    }

    [Fact]
    public async Task RevokeAsync_RecipientCanLeaveButStrangerCannotRemove()
    {
        await ArrangeAliceCalendarAsync();
        await ArrangeAsync(db => db.CalendarShares.Add(
            new CalendarShare { Id = 5, CalendarId = 1, SharedWithUserId = BobId, AccessLevel = ShareAccessLevel.ReadOnly, IsAccepted = true }));

        using (var services = CreateServices())
        {
            Assert.Equal(ServiceResultStatus.Forbidden, (await services.Shares.RevokeAsync(5, CarolId)).Status);
            Assert.True((await services.Shares.RevokeAsync(5, BobId)).Succeeded);
        }

        Assert.False(await QueryAsync(db => db.CalendarShares.AnyAsync()));
    }
}
