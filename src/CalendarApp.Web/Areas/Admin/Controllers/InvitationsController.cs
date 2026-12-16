namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using Microsoft.AspNetCore.Mvc;

/// <summary>Management of the event invitations of all users (Admin and Manager).</summary>
public class InvitationsController : AdminCrudController<AdminInvitationFormViewModel, AdminInvitationViewModel>
{
    private readonly IAdminInvitationService _invitationService;

    public InvitationsController(IAdminInvitationService invitationService, ILogger<InvitationsController> logger)
        : base(invitationService, logger)
    {
        _invitationService = invitationService;
    }

    protected override string EntityName => "invitation";

    protected override int IdOf(AdminInvitationFormViewModel model) => model.Id;

    protected override string DescribeForLog(AdminInvitationFormViewModel model) => $"of event {model.EventId} for {model.UserEmail}";

    protected override async Task PrepareCreateFormAsync(AdminInvitationFormViewModel model, CancellationToken cancellationToken)
    {
        model.AvailableEvents = await _invitationService.GetEventOptionsAsync(cancellationToken);
    }

    // GET: /Admin/Invitations?search=&eventId=&status=&userId=&page=
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminListQuery query, CancellationToken cancellationToken)
    {
        ViewBag.Query = query;
        ViewBag.Events = await _invitationService.GetEventOptionsAsync(cancellationToken);
        return View(await _invitationService.GetPagedAsync(query, cancellationToken));
    }

    // GET: /Admin/Invitations/Create?eventId=
    [HttpGet]
    public async Task<IActionResult> Create(int? eventId, CancellationToken cancellationToken)
    {
        var model = new AdminInvitationFormViewModel { EventId = eventId ?? 0 };
        await PrepareCreateFormAsync(model, cancellationToken);
        return View(model);
    }
}
