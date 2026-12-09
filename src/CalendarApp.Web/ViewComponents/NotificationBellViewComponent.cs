namespace CalendarApp.Web.ViewComponents;

using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>The navbar bell: unread count and a dropdown of the newest notifications. Renders nothing for anonymous users.</summary>
public class NotificationBellViewComponent : ViewComponent
{
    private const int RecentCount = 5;

    private readonly INotificationService _notificationService;

    public NotificationBellViewComponent(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (UserClaimsPrincipal.Identity?.IsAuthenticated != true)
        {
            return Content(string.Empty);
        }

        var userId = UserClaimsPrincipal.GetUserId();
        return View(new NotificationBellViewModel
        {
            UnreadCount = await _notificationService.GetUnreadCountAsync(userId),
            Recent = await _notificationService.GetRecentAsync(userId, RecentCount)
        });
    }
}
