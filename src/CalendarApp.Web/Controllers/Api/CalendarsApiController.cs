namespace CalendarApp.Web.Controllers.Api;

using CalendarApp.Application.DTOs;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>The calendars the current user owns or that were shared with them (accepted).</summary>
[Route("api/calendars")]
public class CalendarsApiController : ApiControllerBase
{
    private readonly ICalendarService _calendarService;
    private readonly ILogger<CalendarsApiController> _logger;

    public CalendarsApiController(ICalendarService calendarService, ILogger<CalendarsApiController> logger)
    {
        _calendarService = calendarService;
        _logger = logger;
    }

    // GET: /api/calendars
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CalendarApiDto>>> GetAll(CancellationToken cancellationToken)
    {
        var calendars = await _calendarService.GetCalendarsForUserAsync(User.GetUserId(), cancellationToken);
        return Ok(calendars.Select(c => c.ToApiDto()).ToList());
    }

    // GET: /api/calendars/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _calendarService.GetDetailAsync(id, User.GetUserId(), cancellationToken);
        return result.Succeeded ? Ok(result.Value!.ToApiDto()) : Failure(result);
    }

    // POST: /api/calendars
    [HttpPost]
    public async Task<IActionResult> Create(CalendarApiDto dto, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _calendarService.CreateAsync(dto.ToFormViewModel(0), userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to create a calendar: {Status}", userId, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} created calendar {CalendarId}", userId, result.Value);
        var created = await _calendarService.GetDetailAsync(result.Value, userId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Value }, created.Value!.ToApiDto());
    }

    // PUT: /api/calendars/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CalendarApiDto dto, CancellationToken cancellationToken)
    {
        if (dto.Id != 0 && dto.Id != id)
        {
            return Problem(detail: "The id in the URL and in the body do not match.", statusCode: StatusCodes.Status400BadRequest);
        }

        var userId = User.GetUserId();
        var result = await _calendarService.UpdateAsync(dto.ToFormViewModel(id), userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to update calendar {CalendarId}: {Status}", userId, id, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} updated calendar {CalendarId}", userId, id);
        return NoContent();
    }

    // DELETE: /api/calendars/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _calendarService.DeleteAsync(id, userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to delete calendar {CalendarId}: {Status}", userId, id, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} deleted calendar {CalendarId}", userId, id);
        return NoContent();
    }
}
