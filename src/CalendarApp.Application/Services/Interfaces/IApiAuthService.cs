namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.ViewModels;

/// <summary>
/// Token-based authentication of the Web API (no cookies). Implemented in Infrastructure on top of Identity and JWT.
/// A user has one refresh token at a time; it is replaced on every login and every refresh, so a used token can't be replayed.
/// </summary>
public interface IApiAuthService
{
    Task<ServiceResult<AuthTokensDto>> LoginAsync(LoginViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Registers a user (role User) like the web registration and signs them in with tokens.</summary>
    Task<ServiceResult<AuthTokensDto>> RegisterAsync(RegisterViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Exchanges a valid refresh token for new tokens; the presented token stops working.</summary>
    Task<ServiceResult<AuthTokensDto>> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);
}
