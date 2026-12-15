namespace CalendarApp.Web.Controllers.Api;

using CalendarApp.Application.DTOs;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>Sign-in for API clients: JWT access token plus a one-time refresh token.</summary>
[Route("api/auth")]
[AllowAnonymous]
public class AuthApiController : ApiControllerBase
{
    private readonly IApiAuthService _authService;
    private readonly ILogger<AuthApiController> _logger;

    public AuthApiController(IApiAuthService authService, ILogger<AuthApiController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    // POST: /api/auth/login
    [HttpPost("login")]
    [ProducesResponseType<AuthTokensDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("Failed API sign-in attempt for {Email}", model.Email);
            return Unauthorized(result);
        }

        _logger.LogInformation("User {Email} signed in through the API", model.Email);
        return Ok(result.Value);
    }

    // POST: /api/auth/register
    [HttpPost("register")]
    [ProducesResponseType<AuthTokensDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API registration of {Email} failed: {Errors}", model.Email, result.Errors.Select(e => e.Message));
            return Failure(result);
        }

        _logger.LogInformation("New user {Email} registered through the API", model.Email);
        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    // POST: /api/auth/refresh
    [HttpPost("refresh")]
    [ProducesResponseType<AuthTokensDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(RefreshTokenRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _authService.RefreshAsync(request.RefreshToken, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("API token refresh was rejected");
            return Unauthorized(result);
        }

        return Ok(result.Value);
    }
}
