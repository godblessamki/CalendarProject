namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using Microsoft.AspNetCore.Mvc;

/// <summary>Management of the notifications of all users (Admin and Manager).</summary>
public class NotificationsController : AdminCrudController<AdminNotificationFormViewModel, AdminNotificationViewModel>
{
    private readonly IAdminNotificationService _notificationService;

    public NotificationsController(IAdminNotificationService notificationService, ILogger<NotificationsController> logger)
        : base(notificationService, logger)
    {
        _notificationService = notificationService;
    }

    protected override string EntityName => "notification";

    protected override int IdOf(AdminNotificationFormViewModel model) => model.Id;

    protected override string DescribeForLog(AdminNotificationFormViewModel model) => $"for {model.UserEmail}";

    // GET: /Admin/Notifications?search=&type=&isRead=&userId=&page=
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminListQuery query, CancellationToken cancellationToken)
    {
        ViewBag.Query = query;
        return View(await _notificationService.GetPagedAsync(query, cancellationToken));
    }

    // GET: /Admin/Notifications/Create
    [HttpGet]
    public IActionResult Create() => View(new AdminNotificationFormViewModel());
}
