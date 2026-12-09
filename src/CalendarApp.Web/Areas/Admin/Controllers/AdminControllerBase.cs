namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Base of every Admin Area controller: the area route and access for Admin and Manager.
/// Controllers for critical settings (users, roles) add <c>[Authorize(Roles = Roles.Admin)]</c>,
/// which narrows access to Admin only (all authorize attributes must pass).
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roles.AdminOrManager)]
public abstract class AdminControllerBase : AppControllerBase
{
}
