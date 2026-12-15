namespace CalendarApp.Web.Controllers.Api;

using CalendarApp.Application.DTOs;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Sharing of calendars with other users (the owner or a user with the Manage level).</summary>
public class SharesApiController : ApiControllerBase
{
    private readonly ICalendarShareService _shareService;
    private readonly ILogger<SharesApiController> _logger;

    public SharesApiController(ICalendarShareService shareService, ILogger<SharesApiController> logger)
    {
        _shareService = shareService;
        _logger = logger;
    }

    // GET: /api/calendars/5/shares
    [HttpGet("api/calendars/{calendarId:int}/shares")]
    public async Task<IActionResult> GetForCalendar(int calendarId, CancellationToken cancellationToken)
    {
        var result = await _shareService.GetSharesForCalendarAsync(calendarId, User.GetUserId(), cancellationToken);
        return result.Succeeded ? Ok(result.Value) : Failure(result);
    }

    // POST: /api/calendars/5/shares
    [HttpPost("api/calendars/{calendarId:int}/shares")]
    public async Task<IActionResult> Share(int calendarId, ShareCalendarRequestDto request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _shareService.ShareAsync(request.ToViewModel(calendarId), userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to share calendar {CalendarId}: {Status}", userId, calendarId, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} shared calendar {CalendarId} with {Email}", userId, calendarId, request.Email);
        return CreatedAtAction(nameof(GetForCalendar), new { calendarId }, new { id = result.Value });
    }

    // GET: /api/shares/pending
    /// <summary>Shares offered to the current user that they have not answered yet.</summary>
    [HttpGet("api/shares/pending")]
    public async Task<ActionResult<IReadOnlyList<CalendarShareViewModel>>> GetPending(CancellationToken cancellationToken)
        => Ok(await _shareService.GetPendingSharesAsync(User.GetUserId(), cancellationToken));

    // POST: /api/shares/5/accept
    [HttpPost("api/shares/{id:int}/accept")]
    public Task<IActionResult> Accept(int id, CancellationToken cancellationToken)
        => AnswerAsync(id, accept: true, cancellationToken);

    // POST: /api/shares/5/decline
    [HttpPost("api/shares/{id:int}/decline")]
    public Task<IActionResult> Decline(int id, CancellationToken cancellationToken)
        => AnswerAsync(id, accept: false, cancellationToken);

    // PUT: /api/shares/5
    [HttpPut("api/shares/{id:int}")]
    public async Task<IActionResult> UpdateAccessLevel(int id, UpdateShareRequestDto request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _shareService.UpdateAccessLevelAsync(id, request.AccessLevel, userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to change share {ShareId}: {Status}", userId, id, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} set share {ShareId} to {AccessLevel}", userId, id, request.AccessLevel);
        return NoContent();
    }

    // DELETE: /api/shares/5
    [HttpDelete("api/shares/{id:int}")]
    public async Task<IActionResult> Revoke(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _shareService.RevokeAsync(id, userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to revoke share {ShareId}: {Status}", userId, id, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} revoked share {ShareId}", userId, id);
        return NoContent();
    }

    private async Task<IActionResult> AnswerAsync(int id, bool accept, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = accept
            ? await _shareService.AcceptAsync(id, userId, cancellationToken)
            : await _shareService.DeclineAsync(id, userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to answer share {ShareId}: {Status}", userId, id, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} {Answer} share {ShareId}", userId, accept ? "accepted" : "declined", id);
        return NoContent();
    }
}
