namespace CalendarApp.Web.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Enums;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Sharing calendars with other users and answering the shares offered to the signed-in user.</summary>
public class SharesController : AppControllerBase
{
    private readonly ICalendarShareService _shareService;
    private readonly ILogger<SharesController> _logger;

    public SharesController(ICalendarShareService shareService, ILogger<SharesController> logger)
    {
        _shareService = shareService;
        _logger = logger;
    }

    // GET: /Shares/Create?calendarId=1
    [HttpGet]
    public async Task<IActionResult> Create(int calendarId, CancellationToken cancellationToken)
    {
        var result = await _shareService.GetShareFormAsync(calendarId, User.GetUserId(), cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Shares/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ShareCalendarViewModel model, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!ModelState.IsValid)
        {
            return await RefillFormAsync(model, userId, cancellationToken);
        }

        var result = await _shareService.ShareAsync(model, userId, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                _logger.LogWarning("User {UserName} failed to share calendar {CalendarId}: {Status}", User.Identity?.Name, model.CalendarId, result.Status);
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return await RefillFormAsync(model, userId, cancellationToken);
        }

        _logger.LogInformation("User {UserName} shared calendar {CalendarId} with {Email} ({AccessLevel})", User.Identity?.Name, model.CalendarId, model.Email, model.AccessLevel);
        SetSuccessMessage($"The calendar was shared with {model.Email}. It is awaiting their confirmation.");
        return RedirectToAction(nameof(CalendarsController.Details), "Calendars", new { id = model.CalendarId });
    }

    // POST: /Shares/UpdateAccessLevel/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAccessLevel(int id, int calendarId, ShareAccessLevel accessLevel, CancellationToken cancellationToken)
    {
        var result = await _shareService.UpdateAccessLevelAsync(id, accessLevel, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to change share {ShareId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} changed share {ShareId} to {AccessLevel}", User.Identity?.Name, id, accessLevel);
        SetSuccessMessage("The access level was changed.");
        return RedirectToAction(nameof(CalendarsController.Details), "Calendars", new { id = calendarId });
    }

    // POST: /Shares/Revoke/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id, int calendarId, bool leaving, CancellationToken cancellationToken)
    {
        var result = await _shareService.RevokeAsync(id, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to revoke share {ShareId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} {Action} share {ShareId}", User.Identity?.Name, leaving ? "left" : "revoked", id);
        if (leaving)
        {
            SetSuccessMessage("You left the calendar.");
            return RedirectToAction(nameof(CalendarsController.Index), "Calendars");
        }

        SetSuccessMessage("The share was revoked.");
        return RedirectToAction(nameof(CalendarsController.Details), "Calendars", new { id = calendarId });
    }

    // POST: /Shares/Accept/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id, CancellationToken cancellationToken)
    {
        var result = await _shareService.AcceptAsync(id, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to accept share {ShareId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} accepted share {ShareId}", User.Identity?.Name, id);
        SetSuccessMessage("The shared calendar was accepted.");
        return RedirectToAction(nameof(CalendarsController.Index), "Calendars");
    }

    // POST: /Shares/Decline/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decline(int id, CancellationToken cancellationToken)
    {
        var result = await _shareService.DeclineAsync(id, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to decline share {ShareId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} declined share {ShareId}", User.Identity?.Name, id);
        SetSuccessMessage("The share was declined.");
        return RedirectToAction(nameof(CalendarsController.Index), "Calendars");
    }

    /// <summary>The display-only parts of the form are not posted back, so they are loaded again.</summary>
    private async Task<IActionResult> RefillFormAsync(ShareCalendarViewModel model, string userId, CancellationToken cancellationToken)
    {
        var form = await _shareService.GetShareFormAsync(model.CalendarId, userId, cancellationToken);
        if (!form.Succeeded)
        {
            return form.ToFailureResult(this);
        }

        model.CalendarName = form.Value!.CalendarName;
        model.CanGrantManage = form.Value.CanGrantManage;
        return View(model);
    }
}
