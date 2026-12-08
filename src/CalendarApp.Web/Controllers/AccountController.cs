namespace CalendarApp.Web.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

public class AccountController : Controller
{
  private readonly IAccountService _accountService;
  private readonly ILogger<AccountController> _logger;

  // DI
  public AccountController(IAccountService accountService, ILogger<AccountController> logger)
  {
    _accountService = accountService;
    _logger = logger;
  }

  // GET: /Account/Register
  [HttpGet]
  [AllowAnonymous]
  public IActionResult Register()
  {
    if (User.Identity?.IsAuthenticated == true)
    {
      return RedirectToAction("Index", "Home");
    }

    return View();
  }

  // POST: /Account/Register
  [HttpPost]
  [AllowAnonymous]
  // poistka proti cross-site request forgery
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Register(RegisterViewModel model)
  {
    if (!ModelState.IsValid)
    {
      return View(model);
    }

    var result = await _accountService.RegisterAsync(model, HttpContext.RequestAborted);

    if (result.Succeeded)
    {
      _logger.LogInformation("New user {Email} registered", model.Email);
      return RedirectToAction("Index", "Home");
    }

    _logger.LogWarning("Registration of {Email} failed: {Errors}", model.Email, result.Errors.Select(e => e.Message));
    AddErrors(result);
    return View(model);
  }

  // GET: /Account/Login
  [HttpGet]
  [AllowAnonymous]
  public IActionResult Login(string? returnUrl = null)
  {
    if (User.Identity?.IsAuthenticated == true)
    {
      return RedirectToAction("Index", "Home");
    }

    ViewData["ReturnUrl"] = returnUrl;
    return View();
  }

  // POST: /Account/Login
  [HttpPost]
  [AllowAnonymous]
  // poistka proti cross-site request forgery
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
  {
    ViewData["ReturnUrl"] = returnUrl;

    if (!ModelState.IsValid)
    {
      return View(model);
    }

    var result = await _accountService.LoginAsync(model, HttpContext.RequestAborted);

    if (result.Succeeded)
    {
      _logger.LogInformation("User {Email} signed in", model.Email);

      if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
      {
        return Redirect(returnUrl);
      }

      return RedirectToAction("Index", "Home");
    }

    _logger.LogWarning("Failed sign-in attempt for {Email}", model.Email);
    AddErrors(result);
    return View(model);
  }

  // POST: /Account/Logout
  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Logout()
  {
    await _accountService.LogoutAsync();
    _logger.LogInformation("User {UserName} signed out", User.Identity?.Name);
    return RedirectToAction("Index", "Home");
  }

  // GET: /Account/AccessDenied
  [HttpGet]
  [AllowAnonymous]
  public IActionResult AccessDenied()
  {
    _logger.LogWarning("Access denied for {UserName} on {Path}", User.Identity?.Name, Request.Query["ReturnUrl"].ToString());
    return View();
  }

  private void AddErrors(ServiceResult result)
  {
    foreach (var error in result.Errors)
    {
      ModelState.AddModelError(error.Field ?? string.Empty, error.Message);
    }
  }
}
