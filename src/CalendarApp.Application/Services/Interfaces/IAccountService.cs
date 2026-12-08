namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.ViewModels;

/// <summary>
/// Registration and cookie sign-in. Implemented in Infrastructure on top of ASP.NET Core Identity,
/// so controllers never touch UserManager/SignInManager.
/// </summary>
public interface IAccountService
{
    /// <summary>Creates the account, adds it to the User role and signs it in.</summary>
    Task<ServiceResult> RegisterAsync(RegisterViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Signs in with e-mail and password.</summary>
    Task<ServiceResult> LoginAsync(LoginViewModel model, CancellationToken cancellationToken = default);

    Task LogoutAsync();
}
