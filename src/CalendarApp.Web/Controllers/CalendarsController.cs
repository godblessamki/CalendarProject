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
    private readonly ILogger<CalendarsController> _logger;

    public CalendarsController(ICalendarService calendarService, ILogger<CalendarsController> logger)
    {
        _calendarService = calendarService;
        _logger = logger;
    }

    // GET: /Calendars
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await _calendarService.GetCalendarsForUserAsync(User.GetUserId(), cancellationToken));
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
        SetSuccessMessage($"Kalendár „{model.Name}“ bol vytvorený.");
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
        SetSuccessMessage($"Kalendár „{model.Name}“ bol upravený.");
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
        SetSuccessMessage("Kalendár bol zmazaný.");
        return RedirectToAction(nameof(Index));
    }
}
