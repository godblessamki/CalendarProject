namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Base of every Admin Area controller: the area route and access for Admin and Manager.
/// Controllers for critical settings (users, roles) add <c>[Authorize(Roles = Roles.Admin)]</c>,
/// which narrows access to Admin only (all authorize attributes must pass).
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roles.AdminOrManager)]
public abstract class AdminControllerBase : Controller
{
    /// <summary>TempData key of the success message shown by the _StatusMessage partial.</summary>
    public const string SuccessMessageKey = "Success";

    protected void SetSuccessMessage(string message) => TempData[SuccessMessageKey] = message;
}
