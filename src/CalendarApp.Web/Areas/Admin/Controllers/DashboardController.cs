namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

/// <summary>Entry page of the Admin Area with statistics.</summary>
public class DashboardController : AdminControllerBase
{
    private readonly IAdminStatisticsService _statisticsService;

    public DashboardController(IAdminStatisticsService statisticsService)
    {
        _statisticsService = statisticsService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await _statisticsService.GetAsync(cancellationToken));
    }
}
