namespace CalendarApp.Web.Controllers.Api;

using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>The current user's notifications (reminders appear once they are due).</summary>
[Route("api/notifications")]
public class NotificationsApiController : ApiControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<NotificationsApiController> _logger;

    public NotificationsApiController(INotificationService notificationService, ILogger<NotificationsApiController> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    // GET: /api/notifications
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationViewModel>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _notificationService.GetForUserAsync(User.GetUserId(), cancellationToken));

    // GET: /api/notifications/unread-count
    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> GetUnreadCount(CancellationToken cancellationToken)
        => Ok(await _notificationService.GetUnreadCountAsync(User.GetUserId(), cancellationToken));

    // GET: /api/notifications/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _notificationService.GetByIdAsync(id, User.GetUserId(), cancellationToken);
        return result.Succeeded ? Ok(result.Value) : Failure(result);
    }

    // POST: /api/notifications/5/read
    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _notificationService.MarkAsReadAsync(id, userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to mark notification {NotificationId} as read: {Status}", userId, id, result.Status);
            return Failure(result);
        }

        return NoContent();
    }

    // POST: /api/notifications/read-all
    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await _notificationService.MarkAllAsReadAsync(userId, cancellationToken);
        _logger.LogInformation("API: user {UserId} marked all notifications as read", userId);
        return NoContent();
    }

    // DELETE: /api/notifications/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _notificationService.DeleteAsync(id, userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to delete notification {NotificationId}: {Status}", userId, id, result.Status);
            return Failure(result);
        }

        return NoContent();
    }
}
