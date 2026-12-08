namespace CalendarApp.Web.Extensions;

using CalendarApp.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

/// <summary>Turns Application-layer <see cref="ServiceResult"/>s into MVC results and ModelState errors.</summary>
public static class ServiceResultExtensions
{
    /// <summary>Copies the errors into ModelState; errors without a field become form-level errors.</summary>
    public static void AddToModelState(this ServiceResult result, ModelStateDictionary modelState)
    {
        foreach (var error in result.Errors)
        {
            modelState.AddModelError(error.Field ?? string.Empty, error.Message);
        }
    }

    /// <summary>The HTTP result for a failed operation: 404, 403 (via the auth handler) or 400.</summary>
    public static IActionResult ToFailureResult(this ServiceResult result, ControllerBase controller)
    {
        return result.Status switch
        {
            ServiceResultStatus.NotFound => controller.NotFound(),
            ServiceResultStatus.Forbidden => controller.Forbid(),
            ServiceResultStatus.Invalid => controller.BadRequest(),
            _ => throw new InvalidOperationException("A successful result has no failure response.")
        };
    }
}
