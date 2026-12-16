namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using Microsoft.AspNetCore.Mvc;

/// <summary>Management of the calendar shares of all users (Admin and Manager).</summary>
public class SharesController : AdminCrudController<AdminShareFormViewModel, AdminShareViewModel>
{
    private readonly IAdminShareService _shareService;

    public SharesController(IAdminShareService shareService, ILogger<SharesController> logger)
        : base(shareService, logger)
    {
        _shareService = shareService;
    }

    protected override string EntityName => "share";

    protected override int IdOf(AdminShareFormViewModel model) => model.Id;

    protected override string DescribeForLog(AdminShareFormViewModel model) => $"of calendar {model.CalendarId} for {model.UserEmail}";

    protected override async Task PrepareCreateFormAsync(AdminShareFormViewModel model, CancellationToken cancellationToken)
    {
        model.AvailableCalendars = await _shareService.GetCalendarOptionsAsync(cancellationToken);
    }

    // GET: /Admin/Shares?search=&calendarId=&isAccepted=&userId=&page=
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminListQuery query, CancellationToken cancellationToken)
    {
        ViewBag.Query = query;
        ViewBag.Calendars = await _shareService.GetCalendarOptionsAsync(cancellationToken);
        return View(await _shareService.GetPagedAsync(query, cancellationToken));
    }

    // GET: /Admin/Shares/Create?calendarId=
    [HttpGet]
    public async Task<IActionResult> Create(int? calendarId, CancellationToken cancellationToken)
    {
        var model = new AdminShareFormViewModel { CalendarId = calendarId ?? 0 };
        await PrepareCreateFormAsync(model, cancellationToken);
        return View(model);
    }
}
