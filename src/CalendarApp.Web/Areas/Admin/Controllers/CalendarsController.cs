namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Management of all calendars (Admin and Manager).</summary>
public class CalendarsController : AdminControllerBase
{
    private readonly IAdminCalendarService _calendarService;
    private readonly ILogger<CalendarsController> _logger;

    public CalendarsController(IAdminCalendarService calendarService, ILogger<CalendarsController> logger)
    {
        _calendarService = calendarService;
        _logger = logger;
    }

    // GET: /Admin/Calendars?search=&userId=&page=
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminListQuery query, CancellationToken cancellationToken)
    {
        return View(await _calendarService.GetPagedAsync(query, cancellationToken));
    }

    // GET: /Admin/Calendars/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _calendarService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // GET: /Admin/Calendars/Create
    [HttpGet]
    public IActionResult Create() => View(new AdminCalendarFormViewModel());

    // POST: /Admin/Calendars/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminCalendarFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _calendarService.CreateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} created calendar {CalendarId} ({CalendarName}) for {OwnerEmail}", User.Identity?.Name, result.Value, model.Name, model.OwnerEmail);
        SetSuccessMessage($"Calendar “{model.Name}” was created.");
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    // GET: /Admin/Calendars/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _calendarService.GetForEditAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Calendars/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminCalendarFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _calendarService.UpdateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} updated calendar {CalendarId}", User.Identity?.Name, id);
        SetSuccessMessage($"Calendar “{model.Name}” was updated.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Admin/Calendars/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _calendarService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Calendars/Delete/5
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await _calendarService.DeleteAsync(id, cancellationToken);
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
