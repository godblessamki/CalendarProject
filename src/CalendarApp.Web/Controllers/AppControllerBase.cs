namespace CalendarApp.Web.Controllers;

using Microsoft.AspNetCore.Mvc;

/// <summary>Base of the MVC controllers: the success message shown by the _StatusMessage partial.</summary>
public abstract class AppControllerBase : Controller
{
    /// <summary>TempData key of the success message shown by the _StatusMessage partial.</summary>
    public const string SuccessMessageKey = "Success";

    protected void SetSuccessMessage(string message) => TempData[SuccessMessageKey] = message;
}
