namespace CalendarApp.Infrastructure.Identity;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using Microsoft.AspNetCore.Identity;

/// <summary><see cref="IAccountService"/> on top of ASP.NET Core Identity (cookie sign-in).</summary>
public class AccountService : IAccountService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly TimeProvider _timeProvider;

    public AccountService(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, TimeProvider timeProvider)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult> RegisterAsync(RegisterViewModel model, CancellationToken cancellationToken = default)
    {
        var (user, failure) = await UserRegistration.CreateUserAsync(_userManager, _timeProvider, model);
        if (user is null)
        {
            return ToFailure(failure!);
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> LoginAsync(LoginViewModel model, CancellationToken cancellationToken = default)
    {
        var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

        if (result.Succeeded)
        {
            return ServiceResult.Success();
        }

        return result.IsNotAllowed
            ? ServiceResult.Invalid("Signing in with this account is not allowed.")
            : ServiceResult.Invalid("Invalid e-mail or password.");
    }

    public Task LogoutAsync() => _signInManager.SignOutAsync();

    private static ServiceResult ToFailure(IdentityResult result)
    {
        return ServiceResult.Invalid(result.Errors.Select(e => new ServiceError(e.Description)));
    }
}
