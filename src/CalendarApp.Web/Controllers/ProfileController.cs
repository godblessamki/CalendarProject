namespace CalendarApp.Web.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>The signed-in user's profile: name and profile image. Everything is about the current user only.</summary>
public class ProfileController : AppControllerBase
{
    /// <summary>Slightly above the 2 MB image limit, so the service can answer with its own message; larger bodies are refused outright.</summary>
    private const long MaxRequestBytes = IProfileImageService.MaxFileSizeBytes + 512 * 1024;

    private readonly IUserService _userService;
    private readonly IProfileImageService _profileImageService;
    private readonly ILogger<ProfileController> _logger;

    public ProfileController(IUserService userService, IProfileImageService profileImageService, ILogger<ProfileController> logger)
    {
        _userService = userService;
        _profileImageService = profileImageService;
        _logger = logger;
    }

    // GET: /Profile
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var result = await _userService.GetProfileAsync(User.GetUserId(), cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Profile/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserProfileViewModel model, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (!ModelState.IsValid)
        {
            return await ViewWithProfileAsync(model, userId, cancellationToken);
        }

        var result = await _userService.UpdateProfileAsync(userId, model, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return await ViewWithProfileAsync(model, userId, cancellationToken);
        }

        _logger.LogInformation("User {UserName} updated their profile", User.Identity?.Name);
        SetSuccessMessage("The profile was saved.");
        return RedirectToAction(nameof(Index));
    }

    // POST: /Profile/UploadImage
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> UploadImage(IFormFile? image, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (image is null || image.Length == 0)
        {
            ModelState.AddModelError("Image", "Select an image file.");
            return await ViewWithProfileAsync(null, userId, cancellationToken);
        }

        await using var stream = image.OpenReadStream();
        var result = await _profileImageService.UploadAsync(userId, image.FileName, stream, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to upload a profile image: {Status}", User.Identity?.Name, result.Status);
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return await ViewWithProfileAsync(null, userId, cancellationToken);
        }

        _logger.LogInformation("User {UserName} uploaded a profile image", User.Identity?.Name);
        SetSuccessMessage("The profile picture was uploaded.");
        return RedirectToAction(nameof(Index));
    }

    // POST: /Profile/RemoveImage
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveImage(CancellationToken cancellationToken)
    {
        var result = await _profileImageService.RemoveAsync(User.GetUserId(), cancellationToken);
        if (!result.Succeeded)
        {
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} removed their profile image", User.Identity?.Name);
        SetSuccessMessage("The profile picture was removed.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Re-renders the profile with the validation errors; the read-only parts (e-mail, image, roles) always come from the stored profile.</summary>
    private async Task<IActionResult> ViewWithProfileAsync(UserProfileViewModel? posted, string userId, CancellationToken cancellationToken)
    {
        var stored = await _userService.GetProfileAsync(userId, cancellationToken);
        if (!stored.Succeeded)
        {
            return stored.ToFailureResult(this);
        }

        var model = stored.Value!;
        if (posted is not null)
        {
            model.FirstName = posted.FirstName;
            model.LastName = posted.LastName;
        }

        return View(nameof(Index), model);
    }
}
