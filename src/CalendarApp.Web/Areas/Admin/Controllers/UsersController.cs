namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>User management (Admin only: users and roles are critical settings). The password hash can not be edited.</summary>
[Authorize(Roles = Roles.Admin)]
public class UsersController : AdminControllerBase
{
    private readonly IAdminUserService _userService;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IAdminUserService userService, ILogger<UsersController> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    // GET: /Admin/Users?search=&role=&page=
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminListQuery query, CancellationToken cancellationToken)
    {
        ViewBag.Query = query;
        return View(await _userService.GetPagedAsync(query, cancellationToken));
    }

    // GET: /Admin/Users/Details/abc
    [HttpGet]
    public async Task<IActionResult> Details(string id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // GET: /Admin/Users/Create
    [HttpGet]
    public IActionResult Create() => View(new AdminUserFormViewModel { Roles = [Roles.User] });

    // POST: /Admin/Users/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminUserFormViewModel model, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(AdminUserFormViewModel.Password), "Počiatočné heslo je povinné.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _userService.CreateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} created user {NewUserId} ({Email})", User.Identity?.Name, result.Value, model.Email);
        SetSuccessMessage("Používateľ bol vytvorený.");
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    // GET: /Admin/Users/Edit/abc
    [HttpGet]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetForEditAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Users/Edit/abc
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, AdminUserFormViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _userService.UpdateAsync(model, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} updated user {EditedUserId}", User.Identity?.Name, id);
        SetSuccessMessage("Používateľ bol upravený.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Admin/Users/Delete/abc
    [HttpGet]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var result = await _userService.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Users/Delete/abc
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id, CancellationToken cancellationToken)
    {
        var result = await _userService.DeleteAsync(id, User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to delete user {DeletedUserId}: {Status}", User.Identity?.Name, id, result.Status);
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            // A business rule (own account, last administrator): show the reason on the confirmation page.
            result.AddToModelState(ModelState);
            var detail = await _userService.GetDetailAsync(id, cancellationToken);
            return detail.Succeeded ? View(nameof(Delete), detail.Value) : detail.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} deleted user {DeletedUserId}", User.Identity?.Name, id);
        SetSuccessMessage("Používateľ bol zmazaný.");
        return RedirectToAction(nameof(Index));
    }
}
