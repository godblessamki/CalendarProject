namespace CalendarApp.Infrastructure.Authentication;

using System.Text;
using Microsoft.IdentityModel.Tokens;

/// <summary>Settings of the Web API JWT bearer tokens (the <c>Jwt</c> section of appsettings.json).</summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HS256 needs a key of at least 256 bits.</summary>
    public const int MinKeyBytes = 32;

    public string Issuer { get; set; } = "CalendarApp";
    public string Audience { get; set; } = "CalendarApp.Api";

    /// <summary>Signing key. The one in appsettings.json is for development only: set <c>Jwt__Key</c> (environment variable or user secrets) elsewhere.</summary>
    public string Key { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 30;
    public int RefreshTokenDays { get; set; } = 14;

    /// <summary>Fails fast at startup instead of issuing tokens that are unsafe or can't be validated.</summary>
    public void Validate()
    {
        if (Encoding.UTF8.GetByteCount(Key) < MinKeyBytes)
        {
            throw new InvalidOperationException($"Jwt:Key must be at least {MinKeyBytes} bytes long.");
        }

        if (AccessTokenMinutes <= 0 || RefreshTokenDays <= 0)
        {
            throw new InvalidOperationException("Jwt:AccessTokenMinutes and Jwt:RefreshTokenDays must be positive.");
        }
    }

    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Key));

    /// <summary>The validation rules of the bearer scheme, also used to check tokens in tests. Claim names are not remapped.</summary>
    public TokenValidationParameters ToValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = SigningKey,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateLifetime = true,
        RequireExpirationTime = true,
        ClockSkew = TimeSpan.FromMinutes(1)
    };
}
