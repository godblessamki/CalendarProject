namespace CalendarApp.Application.DTOs;

/// <summary>Result of API login, registration and refresh: a short-lived access token and a one-time refresh token.</summary>
public sealed record AuthTokensDto(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    string UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles);
