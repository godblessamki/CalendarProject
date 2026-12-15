namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Management of the event invitations of all users (Admin and Manager).</summary>
public class InvitationsController : AdminControllerBase
{
    private readonly IAdminInvitationService _invitationService;
    private readonly ILogger<InvitationsController> _logger;

    public InvitationsController(IAdminInvitationService invitationService, ILogger<InvitationsController> logger)
    {
        _invitationService = invitationService;
        _logger = logger;
    }

    // GET: /Admin/Invitations?search=&eventId=&status=&userId=&page=
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminListQuery query, CancellationToken cancellationToken)
    {
        ViewBag.Query = query;
        ViewBag.Events = await _invitationService.GetEventOptionsAsync(cancellationToken);
        return View(await _invitationService.GetPagedAsync(query, cancellationToken));
    }

    // GET: /Admin/Invitations/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _invitationService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // GET: /Admin/Invitations/Create?eventId=
    [HttpGet]
    public async Task<IActionResult> Create(int? eventId, CancellationToken cancellationToken)
    {
        return View(await WithOptionsAsync(new AdminInvitationFormViewModel { EventId = eventId ?? 0 }, cancellationToken));
    }

    // POST: /Admin/Invitations/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminInvitationFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(await WithOptionsAsync(model, cancellationToken));
        }

        var result = await _invitationService.CreateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            result.AddToModelState(ModelState);
            return View(await WithOptionsAsync(model, cancellationToken));
        }

        _logger.LogInformation("User {UserName} created invitation {InvitationId} of event {EventId} for {UserEmail}", User.Identity?.Name, result.Value, model.EventId, model.UserEmail);
        SetSuccessMessage("The invitation was created.");
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    // GET: /Admin/Invitations/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _invitationService.GetForEditAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Invitations/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminInvitationFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _invitationService.UpdateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} updated invitation {InvitationId}", User.Identity?.Name, id);
        SetSuccessMessage("The invitation was updated.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Admin/Invitations/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _invitationService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Invitations/Delete/5
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await _invitationService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to delete invitation {InvitationId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} deleted invitation {InvitationId}", User.Identity?.Name, id);
        SetSuccessMessage("The invitation was deleted.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<AdminInvitationFormViewModel> WithOptionsAsync(AdminInvitationFormViewModel model, CancellationToken cancellationToken)
    {
        model.AvailableEvents = await _invitationService.GetEventOptionsAsync(cancellationToken);
        return model;
    }
}
