namespace CalendarApp.Web.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Enums;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Inviting users to events and answering the invitations the signed-in user received.</summary>
public class InvitationsController : AppControllerBase
{
    private readonly IInvitationService _invitationService;
    private readonly ILogger<InvitationsController> _logger;

    public InvitationsController(IInvitationService invitationService, ILogger<InvitationsController> logger)
    {
        _invitationService = invitationService;
        _logger = logger;
    }

    // GET: /Invitations
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await _invitationService.GetInvitationsForUserAsync(User.GetUserId(), pendingOnly: false, cancellationToken));
    }

    // POST: /Invitations/Respond/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Respond(int id, InvitationStatus response, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await _invitationService.RespondAsync(id, response, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to answer invitation {InvitationId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} answered invitation {InvitationId} with {Response}", User.Identity?.Name, id, response);
        SetSuccessMessage("Your reply was sent.");

        // Only local URLs: an open redirect would let a crafted form send the user elsewhere.
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    // GET: /Invitations/Create?eventId=1
    [HttpGet]
    public async Task<IActionResult> Create(int eventId, CancellationToken cancellationToken)
    {
        var result = await _invitationService.GetInviteFormAsync(eventId, User.GetUserId(), cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Invitations/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InviteUserViewModel model, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!ModelState.IsValid)
        {
            return await RefillFormAsync(model, userId, cancellationToken);
        }

        var result = await _invitationService.InviteAsync(model, userId, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                _logger.LogWarning("User {UserName} failed to invite to event {EventId}: {Status}", User.Identity?.Name, model.EventId, result.Status);
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return await RefillFormAsync(model, userId, cancellationToken);
        }

        _logger.LogInformation("User {UserName} invited {Email} to event {EventId}", User.Identity?.Name, model.Email, model.EventId);
        SetSuccessMessage($"The invitation for {model.Email} was sent.");
        return RedirectToAction(nameof(EventsController.Details), "Events", new { id = model.EventId });
    }

    // POST: /Invitations/Cancel/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, int eventId, CancellationToken cancellationToken)
    {
        var result = await _invitationService.CancelAsync(id, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to cancel invitation {InvitationId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} cancelled invitation {InvitationId}", User.Identity?.Name, id);
        SetSuccessMessage("The invitation was cancelled.");
        return RedirectToAction(nameof(EventsController.Details), "Events", new { id = eventId });
    }

    /// <summary>The display-only title is not posted back, so it is loaded again.</summary>
    private async Task<IActionResult> RefillFormAsync(InviteUserViewModel model, string userId, CancellationToken cancellationToken)
    {
        var form = await _invitationService.GetInviteFormAsync(model.EventId, userId, cancellationToken);
        if (!form.Succeeded)
        {
            return form.ToFailureResult(this);
        }

        model.EventTitle = form.Value!.EventTitle;
        return View(model);
    }
}
