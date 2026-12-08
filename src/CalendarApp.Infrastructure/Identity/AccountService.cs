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
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
        };

        var created = await _userManager.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            return ToFailure(created);
        }

        // Roles are seeded at startup (DbInitializer); without the role the account would be unusable, so undo it.
        var addedToRole = await _userManager.AddToRoleAsync(user, Roles.User);
        if (!addedToRole.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return ToFailure(addedToRole);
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
            ? ServiceResult.Invalid("Prihlásenie tohto účtu nie je povolené.")
            : ServiceResult.Invalid("Neplatný e-mail alebo heslo.");
    }

    public Task LogoutAsync() => _signInManager.SignOutAsync();

    private static ServiceResult ToFailure(IdentityResult result)
    {
        return ServiceResult.Invalid(result.Errors.Select(e => new ServiceError(e.Description)));
    }
}
