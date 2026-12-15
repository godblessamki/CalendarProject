namespace CalendarApp.Web.Controllers.Api;

using CalendarApp.Application.Common;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Base of the Web API controllers: JSON, automatic model validation (<see cref="ApiControllerAttribute"/>) and the
/// JWT bearer scheme only (<see cref="ApiAuth.Scheme"/>). Requiring that scheme explicitly keeps the cookie out of the API
/// (no CSRF) and makes an unauthenticated call answer 401 instead of redirecting to the login page.
/// Controllers contain no logic: they pass the current user id to the Application services.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = ApiAuth.Scheme)]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// The JSON error for a failed service call: 404, 403 or 400 as problem details. Not <c>ToFailureResult</c>:
    /// <c>Forbid()</c> would go through the cookie scheme and redirect to the access-denied page.
    /// </summary>
    protected IActionResult Failure(ServiceResult result)
    {
        switch (result.Status)
        {
            case ServiceResultStatus.NotFound:
                return Problem(detail: result.Errors.FirstOrDefault()?.Message, statusCode: StatusCodes.Status404NotFound);
            case ServiceResultStatus.Forbidden:
                return Problem(detail: result.Errors.FirstOrDefault()?.Message, statusCode: StatusCodes.Status403Forbidden);
            default:
                result.AddToModelState(ModelState);
                return ValidationProblem(ModelState);
        }
    }

    protected IActionResult Unauthorized(ServiceResult result)
        => Problem(detail: result.Errors.FirstOrDefault()?.Message, statusCode: StatusCodes.Status401Unauthorized);
}
