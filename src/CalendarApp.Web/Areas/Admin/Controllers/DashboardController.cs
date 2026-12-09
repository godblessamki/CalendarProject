namespace CalendarApp.Web.Areas.Admin.Controllers;

using Microsoft.AspNetCore.Mvc;

/// <summary>Entry page of the Admin Area. Statistics follow with the full Admin Area (#14).</summary>
public class DashboardController : AdminControllerBase
{
    [HttpGet]
    public IActionResult Index() => View();
}
