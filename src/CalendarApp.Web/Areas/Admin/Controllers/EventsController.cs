namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Management of all events (Admin and Manager).</summary>
public class EventsController : AdminControllerBase
{
    private readonly IAdminEventService _eventService;
    private readonly ILogger<EventsController> _logger;

    public EventsController(IAdminEventService eventService, ILogger<EventsController> logger)
    {
        _eventService = eventService;
        _logger = logger;
    }

    // GET: /Admin/Events?search=&calendarId=&categoryId=&page=
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminListQuery query, CancellationToken cancellationToken)
    {
        var options = await _eventService.GetFilterOptionsAsync(cancellationToken);
        return View(new AdminEventListViewModel
        {
            Page = await _eventService.GetPagedAsync(query, cancellationToken),
            Calendars = options.Calendars,
            Categories = options.Categories,
            CalendarId = query.CalendarId,
            CategoryId = query.CategoryId
        });
    }

    // GET: /Admin/Events/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _eventService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // GET: /Admin/Events/Create?calendarId=1
    [HttpGet]
    public async Task<IActionResult> Create(int? calendarId, CancellationToken cancellationToken)
    {
        return View(await _eventService.GetCreateModelAsync(calendarId, cancellationToken));
    }

    // POST: /Admin/Events/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EventCreateViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await _eventService.PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }

        var result = await _eventService.CreateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            await _eventService.PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }

        _logger.LogInformation("User {UserName} created event {EventId} ({Title}) in calendar {CalendarId}", User.Identity?.Name, result.Value, model.Title, model.CalendarId);
        SetSuccessMessage($"Udalosť „{model.Title}“ bola vytvorená.");
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    // GET: /Admin/Events/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _eventService.GetForEditAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Events/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EventEditViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await _eventService.PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }

        var result = await _eventService.UpdateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            await _eventService.PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }

        _logger.LogInformation("User {UserName} updated event {EventId}", User.Identity?.Name, id);
        SetSuccessMessage($"Udalosť „{model.Title}“ bola upravená.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Admin/Events/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _eventService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Events/Delete/5
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await _eventService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to delete event {EventId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} deleted event {EventId}", User.Identity?.Name, id);
        SetSuccessMessage("Udalosť bola zmazaná.");
        return RedirectToAction(nameof(Index));
    }
}
