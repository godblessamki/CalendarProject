namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Management of the calendar shares of all users (Admin and Manager).</summary>
public class SharesController : AdminControllerBase
{
    private readonly IAdminShareService _shareService;
    private readonly ILogger<SharesController> _logger;

    public SharesController(IAdminShareService shareService, ILogger<SharesController> logger)
    {
        _shareService = shareService;
        _logger = logger;
    }

    // GET: /Admin/Shares?search=&calendarId=&isAccepted=&userId=&page=
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminListQuery query, CancellationToken cancellationToken)
    {
        ViewBag.Query = query;
        ViewBag.Calendars = await _shareService.GetCalendarOptionsAsync(cancellationToken);
        return View(await _shareService.GetPagedAsync(query, cancellationToken));
    }

    // GET: /Admin/Shares/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _shareService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // GET: /Admin/Shares/Create?calendarId=
    [HttpGet]
    public async Task<IActionResult> Create(int? calendarId, CancellationToken cancellationToken)
    {
        return View(await WithOptionsAsync(new AdminShareFormViewModel { CalendarId = calendarId ?? 0 }, cancellationToken));
    }

    // POST: /Admin/Shares/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminShareFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(await WithOptionsAsync(model, cancellationToken));
        }

        var result = await _shareService.CreateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            result.AddToModelState(ModelState);
            return View(await WithOptionsAsync(model, cancellationToken));
        }

        _logger.LogInformation("User {UserName} created share {ShareId} of calendar {CalendarId} for {UserEmail}", User.Identity?.Name, result.Value, model.CalendarId, model.UserEmail);
        SetSuccessMessage("Zdieľanie bolo vytvorené.");
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    // GET: /Admin/Shares/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _shareService.GetForEditAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Shares/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminShareFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _shareService.UpdateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} updated share {ShareId}", User.Identity?.Name, id);
        SetSuccessMessage("Zdieľanie bolo upravené.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Admin/Shares/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _shareService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Shares/Delete/5
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await _shareService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to delete share {ShareId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} deleted share {ShareId}", User.Identity?.Name, id);
        SetSuccessMessage("Zdieľanie bolo zmazané.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<AdminShareFormViewModel> WithOptionsAsync(AdminShareFormViewModel model, CancellationToken cancellationToken)
    {
        model.AvailableCalendars = await _shareService.GetCalendarOptionsAsync(cancellationToken);
        return model;
    }
}
