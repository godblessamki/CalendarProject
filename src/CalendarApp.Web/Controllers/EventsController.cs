namespace CalendarApp.Web.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Events in the signed-in user's calendars (own and shared).</summary>
public class EventsController : AppControllerBase
{
    private readonly IEventService _eventService;
    private readonly ICalendarService _calendarService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EventsController> _logger;

    public EventsController(IEventService eventService, ICalendarService calendarService, TimeProvider timeProvider, ILogger<EventsController> logger)
    {
        _eventService = eventService;
        _calendarService = calendarService;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    // GET: /Events?year=2026&month=12&calendarId=1
    [HttpGet]
    public async Task<IActionResult> Index(int? year, int? month, int? calendarId, CancellationToken cancellationToken)
    {
        var today = _timeProvider.GetLocalNow().DateTime;
        var y = year is >= 1 and <= 9998 ? year.Value : today.Year;
        var m = month is >= 1 and <= 12 ? month.Value : today.Month;

        var userId = User.GetUserId();
        var (gridStart, gridEnd) = MonthGridViewModel.RangeFor(y, m);
        var calendarIds = calendarId is int id ? new[] { id } : null;

        var model = new EventListViewModel
        {
            Year = y,
            Month = m,
            Today = today.Date,
            CalendarId = calendarId,
            Calendars = await _calendarService.GetCalendarsForUserAsync(userId, cancellationToken),
            GridOccurrences = await _eventService.GetOccurrencesAsync(userId, gridStart, gridEnd, calendarIds, cancellationToken)
        };
        return View(model);
    }

    // GET: /Events/Week?date=2026-12-15
    [HttpGet]
    public Task<IActionResult> Week(DateTime? date, CancellationToken cancellationToken) => Timeline(CalendarViewMode.Week, date, cancellationToken);

    // GET: /Events/Day?date=2026-12-15
    [HttpGet]
    public Task<IActionResult> Day(DateTime? date, CancellationToken cancellationToken) => Timeline(CalendarViewMode.Day, date, cancellationToken);

    private async Task<IActionResult> Timeline(CalendarViewMode mode, DateTime? date, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        var anchor = (date is { Year: >= 1 and <= 9998 } d ? d : now).Date;
        var userId = User.GetUserId();

        var first = mode == CalendarViewMode.Week ? TimelineViewModel.WeekStart(anchor) : anchor;
        var dayCount = mode == CalendarViewMode.Week ? 7 : 1;
        var occurrences = await _eventService.GetOccurrencesAsync(userId, first, first.AddDays(dayCount).AddTicks(-1), null, cancellationToken);

        return View(mode.ToString(), new EventTimelinePageViewModel
        {
            Header = new CalendarHeaderViewModel { Mode = mode, Anchor = anchor, Today = now.Date },
            Calendars = await _calendarService.GetCalendarsForUserAsync(userId, cancellationToken),
            Timeline = TimelineViewModel.Build(first, dayCount, now, occurrences)
        });
    }

    // GET: /Events/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _eventService.GetDetailAsync(id, User.GetUserId(), cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // GET: /Events/Create?calendarId=1&start=2026-12-24T18:00
    [HttpGet]
    public async Task<IActionResult> Create(int? calendarId, DateTime? start, CancellationToken cancellationToken)
    {
        return View(await _eventService.GetCreateModelAsync(User.GetUserId(), calendarId, start, cancellationToken));
    }

    // POST: /Events/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EventCreateViewModel model, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!ModelState.IsValid)
        {
            await _eventService.PopulateLookupsAsync(model, userId, cancellationToken);
            return View(model);
        }

        var result = await _eventService.CreateAsync(model, userId, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                _logger.LogWarning("User {UserName} failed to create an event in calendar {CalendarId}: {Status}", User.Identity?.Name, model.CalendarId, result.Status);
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            await _eventService.PopulateLookupsAsync(model, userId, cancellationToken);
            return View(model);
        }

        _logger.LogInformation("User {UserName} created event {EventId} ({Title}) in calendar {CalendarId}", User.Identity?.Name, result.Value, model.Title, model.CalendarId);
        SetSuccessMessage($"Udalosť „{model.Title}“ bola vytvorená.");
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    // GET: /Events/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _eventService.GetForEditAsync(id, User.GetUserId(), cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Events/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EventEditViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var userId = User.GetUserId();
        if (!ModelState.IsValid)
        {
            await _eventService.PopulateLookupsAsync(model, userId, cancellationToken);
            return View(model);
        }

        var result = await _eventService.UpdateAsync(model, userId, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                _logger.LogWarning("User {UserName} failed to update event {EventId}: {Status}", User.Identity?.Name, id, result.Status);
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            await _eventService.PopulateLookupsAsync(model, userId, cancellationToken);
            return View(model);
        }

        _logger.LogInformation("User {UserName} updated event {EventId}", User.Identity?.Name, id);
        SetSuccessMessage($"Udalosť „{model.Title}“ bola upravená.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Events/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _eventService.GetDetailAsync(id, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            return result.ToFailureResult(this);
        }

        return result.Value!.CanEdit ? View(result.Value) : Forbid();
    }

    // POST: /Events/Delete/5
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        // Read the calendar first: after the delete the event no longer exists.
        var detail = await _eventService.GetDetailAsync(id, userId, cancellationToken);
        var result = await _eventService.DeleteAsync(id, userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to delete event {EventId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} deleted event {EventId}", User.Identity?.Name, id);
        SetSuccessMessage("Udalosť bola zmazaná.");
        return detail.Succeeded
            ? RedirectToAction(nameof(CalendarsController.Details), "Calendars", new { id = detail.Value!.CalendarId })
            : RedirectToAction(nameof(Index));
    }
}
