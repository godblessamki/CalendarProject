namespace CalendarApp.Web.Controllers.Api;

using CalendarApp.Application.DTOs;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Enums;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Event invitations: the current user's own, and the invitations of an event they can edit.</summary>
public class InvitationsApiController : ApiControllerBase
{
    private readonly IInvitationService _invitationService;
    private readonly ILogger<InvitationsApiController> _logger;

    public InvitationsApiController(IInvitationService invitationService, ILogger<InvitationsApiController> logger)
    {
        _invitationService = invitationService;
        _logger = logger;
    }

    // GET: /api/invitations?pendingOnly=true
    [HttpGet("api/invitations")]
    public async Task<ActionResult<IReadOnlyList<InvitationViewModel>>> GetMine([FromQuery] bool pendingOnly, CancellationToken cancellationToken)
        => Ok(await _invitationService.GetInvitationsForUserAsync(User.GetUserId(), pendingOnly, cancellationToken));

    // PUT: /api/invitations/5/respond
    [HttpPut("api/invitations/{id:int}/respond")]
    public async Task<IActionResult> Respond(int id, RespondInvitationRequestDto request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _invitationService.RespondAsync(id, request.Response, userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to answer invitation {InvitationId}: {Status}", userId, id, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} answered invitation {InvitationId} with {Response}", userId, id, request.Response);
        return NoContent();
    }

    // DELETE: /api/invitations/5
    [HttpDelete("api/invitations/{id:int}")]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _invitationService.CancelAsync(id, userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to cancel invitation {InvitationId}: {Status}", userId, id, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} cancelled invitation {InvitationId}", userId, id);
        return NoContent();
    }

    // GET: /api/events/5/invitations
    [HttpGet("api/events/{eventId:int}/invitations")]
    public async Task<IActionResult> GetForEvent(int eventId, CancellationToken cancellationToken)
    {
        var result = await _invitationService.GetInvitationsForEventAsync(eventId, User.GetUserId(), cancellationToken);
        return result.Succeeded ? Ok(result.Value) : Failure(result);
    }

    // POST: /api/events/5/invitations
    [HttpPost("api/events/{eventId:int}/invitations")]
    public async Task<IActionResult> Invite(int eventId, InviteUserRequestDto request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var result = await _invitationService.InviteAsync(request.ToViewModel(eventId), userId, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API: user {UserId} failed to invite to event {EventId}: {Status}", userId, eventId, result.Status);
            return Failure(result);
        }

        _logger.LogInformation("API: user {UserId} invited {Email} to event {EventId}", userId, request.Email, eventId);
        return CreatedAtAction(nameof(GetForEvent), new { eventId }, new { id = result.Value });
    }
}
