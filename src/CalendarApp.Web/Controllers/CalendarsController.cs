namespace CalendarApp.Web.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>The signed-in user's calendars: owned ones and calendars shared with them.</summary>
public class CalendarsController : AppControllerBase
{
    private readonly ICalendarService _calendarService;
    private readonly ICalendarShareService _shareService;
    private readonly ILogger<CalendarsController> _logger;

    public CalendarsController(ICalendarService calendarService, ICalendarShareService shareService, ILogger<CalendarsController> logger)
    {
        _calendarService = calendarService;
        _shareService = shareService;
        _logger = logger;
    }

    // GET: /Calendars
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        return View(new CalendarIndexViewModel
        {
            Calendars = await _calendarService.GetCalendarsForUserAsync(userId, cancellationToken),
            PendingShares = await _shareService.GetPendingSharesAsync(userId, cancellationToken)
        });
    }

    // GET: /Calendars/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _calendarService.GetDetailAsync(id, User.GetUserId(), cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // GET: /Calendars/Create
    [HttpGet]
    public IActionResult Create() => View(new CalendarFormViewModel());

    // POST: /Calendars/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CalendarFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _calendarService.CreateAsync(model, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} created calendar {CalendarId} ({CalendarName})", User.Identity?.Name, result.Value, model.Name);
        SetSuccessMessage($"Calendar “{model.Name}” was created.");
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    // GET: /Calendars/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _calendarService.GetForEditAsync(id, User.GetUserId(), cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Calendars/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CalendarFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _calendarService.UpdateAsync(model, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                _logger.LogWarning("User {UserName} failed to update calendar {CalendarId}: {Status}", User.Identity?.Name, id, result.Status);
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} updated calendar {CalendarId}", User.Identity?.Name, id);
        SetSuccessMessage($"Calendar “{model.Name}” was updated.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Calendars/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _calendarService.GetDetailAsync(id, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            return result.ToFailureResult(this);
        }

        return result.Value!.CanDelete ? View(result.Value) : Forbid();
    }

    // POST: /Calendars/Delete/5
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await _calendarService.DeleteAsync(id, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to delete calendar {CalendarId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} deleted calendar {CalendarId}", User.Identity?.Name, id);
        SetSuccessMessage("The calendar was deleted.");
        return RedirectToAction(nameof(Index));
    }
}
