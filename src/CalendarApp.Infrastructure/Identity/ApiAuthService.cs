namespace CalendarApp.Infrastructure.Identity;

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;

/// <summary>
/// <see cref="IApiAuthService"/>: JWT access tokens and a rotating refresh token per user. The refresh token is
/// <c>{userId}.{random}</c>; only its SHA-256 hash and expiry are stored (in Identity's user tokens table), so a leaked
/// database does not reveal usable tokens, and every login or refresh replaces it.
/// </summary>
public class ApiAuthService : IApiAuthService
{
    private const string TokenProvider = "CalendarApp.Api";
    private const string TokenName = "RefreshToken";
    private const string InvalidCredentials = "Invalid e-mail or password.";
    private const string InvalidRefreshToken = "Invalid or expired refresh token.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtTokenService _tokenService;
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;

    public ApiAuthService(UserManager<ApplicationUser> userManager, JwtTokenService tokenService, JwtOptions options, TimeProvider timeProvider)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _options = options;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult<AuthTokensDto>> LoginAsync(LoginViewModel model, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null || !await _userManager.CheckPasswordAsync(user, model.Password))
        {
            return ServiceResult<AuthTokensDto>.Invalid(InvalidCredentials);
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return ServiceResult<AuthTokensDto>.Invalid("The account is temporarily locked.");
        }

        return ServiceResult<AuthTokensDto>.Success(await IssueTokensAsync(user));
    }

    public async Task<ServiceResult<AuthTokensDto>> RegisterAsync(RegisterViewModel model, CancellationToken cancellationToken = default)
    {
        var (user, failure) = await UserRegistration.CreateUserAsync(_userManager, _timeProvider, model);
        if (user is null)
        {
            return ServiceResult<AuthTokensDto>.Invalid(failure!.Errors.Select(e => new ServiceError(e.Description, FieldOf(e.Code))));
        }

        return ServiceResult<AuthTokensDto>.Success(await IssueTokensAsync(user));
    }

    public async Task<ServiceResult<AuthTokensDto>> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var separator = refreshToken.IndexOf('.');
        if (separator <= 0)
        {
            return ServiceResult<AuthTokensDto>.Invalid(InvalidRefreshToken);
        }

        var user = await _userManager.FindByIdAsync(refreshToken[..separator]);
        var stored = user is null ? null : await _userManager.GetAuthenticationTokenAsync(user, TokenProvider, TokenName);
        if (user is null || stored is null || !Matches(stored, refreshToken) || await _userManager.IsLockedOutAsync(user))
        {
            return ServiceResult<AuthTokensDto>.Invalid(InvalidRefreshToken);
        }

        // Issuing replaces the stored hash, so the presented token can't be used again.
        return ServiceResult<AuthTokensDto>.Success(await IssueTokensAsync(user));
    }

    private async Task<AuthTokensDto> IssueTokensAsync(ApplicationUser user)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        var (accessToken, accessExpires) = _tokenService.CreateAccessToken(user, roles, now);

        var refreshToken = $"{user.Id}.{Base64Url(RandomNumberGenerator.GetBytes(32))}";
        var refreshExpires = now.AddDays(_options.RefreshTokenDays);
        await _userManager.SetAuthenticationTokenAsync(user, TokenProvider, TokenName, $"{Hash(refreshToken)}|{refreshExpires:O}");

        return new AuthTokensDto(
            accessToken, accessExpires, refreshToken, refreshExpires,
            user.Id, user.Email ?? string.Empty, $"{user.FirstName} {user.LastName}".Trim(), roles);
    }

    /// <summary>Compares the hash in constant time and checks the expiry.</summary>
    private bool Matches(string stored, string presentedToken)
    {
        var parts = stored.Split('|', 2);
        if (parts.Length != 2 || !DateTime.TryParse(parts[1], null, DateTimeStyles.RoundtripKind, out var expires))
        {
            return false;
        }

        var equal = CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(parts[0]), Encoding.ASCII.GetBytes(Hash(presentedToken)));
        return equal && expires > _timeProvider.GetUtcNow().UtcDateTime;
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string? FieldOf(string code) => code switch
    {
        nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName) or nameof(IdentityErrorDescriber.InvalidEmail) => nameof(RegisterViewModel.Email),
        _ when code.StartsWith("Password", StringComparison.Ordinal) => nameof(RegisterViewModel.Password),
        _ => null
    };
}
