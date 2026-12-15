namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Management of the notifications of all users (Admin and Manager).</summary>
public class NotificationsController : AdminControllerBase
{
    private readonly IAdminNotificationService _notificationService;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(IAdminNotificationService notificationService, ILogger<NotificationsController> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    // GET: /Admin/Notifications?search=&type=&isRead=&userId=&page=
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminListQuery query, CancellationToken cancellationToken)
    {
        ViewBag.Query = query;
        return View(await _notificationService.GetPagedAsync(query, cancellationToken));
    }

    // GET: /Admin/Notifications/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _notificationService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // GET: /Admin/Notifications/Create
    [HttpGet]
    public IActionResult Create() => View(new AdminNotificationFormViewModel());

    // POST: /Admin/Notifications/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminNotificationFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _notificationService.CreateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} created notification {NotificationId} for {UserEmail}", User.Identity?.Name, result.Value, model.UserEmail);
        SetSuccessMessage("The notification was created.");
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    // GET: /Admin/Notifications/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _notificationService.GetForEditAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Notifications/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminNotificationFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _notificationService.UpdateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} updated notification {NotificationId}", User.Identity?.Name, id);
        SetSuccessMessage("The notification was updated.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Admin/Notifications/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _notificationService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Notifications/Delete/5
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await _notificationService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to delete notification {NotificationId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} deleted notification {NotificationId}", User.Identity?.Name, id);
        SetSuccessMessage("The notification was deleted.");
        return RedirectToAction(nameof(Index));
    }
}
