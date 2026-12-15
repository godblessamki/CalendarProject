namespace CalendarApp.Web.Controllers.Api;

using CalendarApp.Application.Mapping;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Events of the calendars the current user can access.</summary>
[Route("api/events")]
public class EventsApiController : ApiControllerBase
{
    /// <summary>Longest range of one occurrences query, so a client can't ask for a huge expansion of recurring events.</summary>
    private const int MaxRangeDays = 366;

    private readonly IEventService _eventService;
    private readonly ILogger<EventsApiController> _logger;

    public EventsApiController(IEventService eventService, ILogger<EventsApiController> logger)
    {
        _eventService = eventService;
        _logger = logger;
    }

    // GET: /api/events?from=2026-12-01&to=2027-01-01&calendarIds=1&calendarIds=2
    /// <summary>Occurrences (recurring events expanded) between <paramref name="from"/> (inclusive) and <paramref name="to"/> (exclusive).</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventOccurrenceViewModel>>> GetOccurrences(
        [FromQuery] DateTime from, [FromQuery] DateTime to, [FromQuery] int[]? calendarIds, CancellationToken cancellationToken)
    {
        if (to <= from || (to - from).TotalDays > MaxRangeDays)
        {
            ModelState.AddModelError(nameof(to), $"The end must be after the start and the range can be at most {MaxRangeDays} days.");
            return ValidationProblem(ModelState);
        }

        var occurrences = await _eventService.GetOccurrencesAsync(
            User.GetUserId(), from, to, calendarIds is { Length: > 0 } ? calendarIds : null, cancellationToken);
        return Ok(occurrences);
    }

    // GET: /api/events/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _eventService.GetDetailAsync(id, User.GetUserId(), cancellationToken);
        return result.Succeeded ? Ok(result.Value!.ToApiDto()) : Failure(result);
    }

    // POST: /api/events
    [HttpPost]
    public async Task<IActionResult> Create(EventApiDto dto, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _eventService.CreateAsync(dto.ToCreateViewModel(), userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to create an event: {Status}", userId, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} created event {EventId}", userId, result.Value);
        var created = await _eventService.GetDetailAsync(result.Value, userId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Value }, created.Value!.ToApiDto());
    }

    // PUT: /api/events/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, EventApiDto dto, CancellationToken cancellationToken)
    {
        if (dto.Id != 0 && dto.Id != id)
        {
            return Problem(detail: "The id in the URL and in the body do not match.", statusCode: StatusCodes.Status400BadRequest);
        }

        var userId = User.GetUserId();
        var result = await _eventService.UpdateAsync(dto.ToEditViewModel(id), userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to update event {EventId}: {Status}", userId, id, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} updated event {EventId}", userId, id);
        return NoContent();
    }

    // DELETE: /api/events/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _eventService.DeleteAsync(id, userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to delete event {EventId}: {Status}", userId, id, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} deleted event {EventId}", userId, id);
        return NoContent();
    }
}
