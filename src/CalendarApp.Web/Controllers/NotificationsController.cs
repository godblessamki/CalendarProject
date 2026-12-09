namespace CalendarApp.Web.Controllers;

using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Domain.Enums;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>The signed-in user's in-app notifications.</summary>
public class NotificationsController : AppControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(INotificationService notificationService, ILogger<NotificationsController> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    // GET: /Notifications
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await _notificationService.GetForUserAsync(User.GetUserId(), cancellationToken));
    }

    // POST: /Notifications/Open/5 - marks the notification as read and goes to what it is about.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var notification = await _notificationService.GetByIdAsync(id, userId, cancellationToken);
        if (!notification.Succeeded)
        {
            return notification.ToFailureResult(this);
        }

        var read = await _notificationService.MarkAsReadAsync(id, userId, cancellationToken);
        if (!read.Succeeded)
        {
            return read.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} opened notification {NotificationId}", User.Identity?.Name, id);

        var value = notification.Value!;
        if (value.EventId is int eventId)
        {
            return RedirectToAction(nameof(EventsController.Details), "Events", new { id = eventId });
        }

        return value.Type == NotificationType.CalendarShared
            ? RedirectToAction(nameof(CalendarsController.Index), "Calendars")
            : RedirectToAction(nameof(Index));
    }

    // POST: /Notifications/MarkAsRead/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id, CancellationToken cancellationToken)
    {
        var result = await _notificationService.MarkAsReadAsync(id, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to mark notification {NotificationId} as read: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: /Notifications/MarkAllAsRead
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        await _notificationService.MarkAllAsReadAsync(User.GetUserId(), cancellationToken);

        _logger.LogInformation("User {UserName} marked all notifications as read", User.Identity?.Name);
        SetSuccessMessage("Všetky notifikácie boli označené ako prečítané.");
        return RedirectToAction(nameof(Index));
    }

    // POST: /Notifications/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _notificationService.DeleteAsync(id, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to delete notification {NotificationId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} deleted notification {NotificationId}", User.Identity?.Name, id);
        return RedirectToAction(nameof(Index));
    }
}
