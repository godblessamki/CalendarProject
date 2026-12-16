namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using Microsoft.AspNetCore.Mvc;

/// <summary>Management of all calendars (Admin and Manager).</summary>
public class CalendarsController : AdminCrudController<AdminCalendarFormViewModel, CalendarDetailViewModel>
{
    private readonly IAdminCalendarService _calendarService;

    public CalendarsController(IAdminCalendarService calendarService, ILogger<CalendarsController> logger)
        : base(calendarService, logger)
    {
        _calendarService = calendarService;
    }

    protected override string EntityName => "calendar";

    protected override int IdOf(AdminCalendarFormViewModel model) => model.Id;

    protected override string? LabelOf(AdminCalendarFormViewModel model) => model.Name;

    protected override string DescribeForLog(AdminCalendarFormViewModel model) => $"({model.Name}) for {model.OwnerEmail}";

    // GET: /Admin/Calendars?search=&userId=&page=
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminListQuery query, CancellationToken cancellationToken)
    {
        return View(await _calendarService.GetPagedAsync(query, cancellationToken));
    }

    // GET: /Admin/Calendars/Create
    [HttpGet]
    public IActionResult Create() => View(new AdminCalendarFormViewModel());
}
