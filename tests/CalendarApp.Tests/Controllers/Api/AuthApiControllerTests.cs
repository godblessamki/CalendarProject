namespace CalendarApp.Tests.Controllers.Api;

using System.Security.Claims;
using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.ViewModels;
using CalendarApp.Infrastructure.Authentication;
using CalendarApp.Infrastructure.Data;
using CalendarApp.Infrastructure.Identity;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Controllers.Api;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;

/// <summary>AuthApiController over the real ApiAuthService, Identity UserManager, JWT and SQLite database.</summary>
public class AuthApiControllerTests : IAsyncLifetime, IDisposable
{
    private static readonly JwtOptions Jwt = new() { Key = "unit-test-signing-key-with-at-least-32-bytes!", RefreshTokenDays = 14 };
    private static readonly DateTime Start = DateTime.UtcNow;

    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;
    private DateTime _now = Start;

    public AuthApiControllerTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connection));
        services.AddIdentityCore<ApplicationUser>(o =>
            {
                o.Password.RequiredLength = 8;
                o.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        _provider = services.BuildServiceProvider();

        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();
    }

    public async Task InitializeAsync()
    {
        using var scope = _provider.CreateScope();
        foreach (var role in Roles.All)
        {
            await scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>().CreateAsync(new IdentityRole(role));
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { Id = "u1", UserName = "jan@test.com", Email = "jan@test.com", FirstName = "John", LastName = "Novak" };
        Assert.True((await userManager.CreateAsync(user, "Passw0rd!")).Succeeded);
        Assert.True((await userManager.AddToRolesAsync(user, [Roles.User, Roles.Manager])).Succeeded);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _provider.Dispose();
        _connection.Dispose();
    }

    private async Task<T> WithControllerAsync<T>(Func<AuthApiController, Task<T>> action)
    {
        using var scope = _provider.CreateScope();
        var clock = new MutableTimeProvider(() => _now);
        var service = new ApiAuthService(scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(), new JwtTokenService(Jwt), Jwt, clock);
        return await action(new AuthApiController(service, NullLogger<AuthApiController>.Instance));
    }

    private Task<IActionResult> LoginAsync(string email = "jan@test.com", string password = "Passw0rd!")
        => WithControllerAsync(c => c.Login(new LoginViewModel { Email = email, Password = password }, CancellationToken.None));

    private static AuthTokensDto Tokens(IActionResult result) => Assert.IsType<AuthTokensDto>(Assert.IsType<OkObjectResult>(result).Value);

    private sealed class MutableTimeProvider(Func<DateTime> utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(utcNow(), DateTimeKind.Utc));
    }

    [Fact]
    public async Task Login_ReturnsTokensWhoseAccessTokenCarriesTheUserIdAndRoles()
    {
        var tokens = Tokens(await LoginAsync());

        Assert.Equal(("u1", "jan@test.com", "John Novak"), (tokens.UserId, tokens.Email, tokens.FullName));
        Assert.Equal([Roles.Manager, Roles.User], tokens.Roles.Order());

        var validated = await new JsonWebTokenHandler().ValidateTokenAsync(tokens.AccessToken, Jwt.ToValidationParameters());
        Assert.True(validated.IsValid, validated.Exception?.Message);
        var principal = new ClaimsPrincipal(validated.ClaimsIdentity);
        Assert.Equal("u1", principal.GetUserId());
        Assert.True(principal.IsInRole(Roles.Manager));
        Assert.True(principal.IsInRole(Roles.User));
        Assert.False(principal.IsInRole(Roles.Admin));
    }

    [Fact]
    public async Task AccessToken_IsRejectedWhenTamperedExpiredOrSignedWithAnotherKey()
    {
        var token = Tokens(await LoginAsync()).AccessToken;
        var handler = new JsonWebTokenHandler();

        var tampered = token[..^3] + (token[^3] == 'A' ? "BBB" : "AAA");
        Assert.False((await handler.ValidateTokenAsync(tampered, Jwt.ToValidationParameters())).IsValid);

        var otherKey = new JwtOptions { Key = "another-signing-key-with-at-least-32-bytes!!" };
        Assert.False((await handler.ValidateTokenAsync(token, otherKey.ToValidationParameters())).IsValid);

        var expired = new JwtTokenService(Jwt).CreateAccessToken(new ApplicationUser { Id = "u1", UserName = "x" }, [], DateTime.UtcNow.AddHours(-2)).Token;
        Assert.False((await handler.ValidateTokenAsync(expired, Jwt.ToValidationParameters())).IsValid);
    }

    [Theory]
    [InlineData("jan@test.com", "wrong-password")]
    [InlineData("nobody@test.com", "Passw0rd!")]
    public async Task Login_WithBadCredentialsIsUnauthorizedWithProblemDetails(string email, string password)
    {
        var result = await LoginAsync(email, password);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(401, objectResult.StatusCode);
        Assert.Equal(401, Assert.IsType<ProblemDetails>(objectResult.Value).Status);
    }

    [Fact]
    public async Task Register_CreatesAUserWithTheUserRoleAndTokens_DuplicateAndWeakPasswordAreValidationProblems()
    {
        var created = await WithControllerAsync(c => c.Register(
            new RegisterViewModel { FirstName = "Eva", LastName = "New", Email = "eva@test.com", Password = "Passw0rd!", ConfirmPassword = "Passw0rd!" }, CancellationToken.None));

        var tokens = Assert.IsType<AuthTokensDto>(Assert.IsType<ObjectResult>(created).Value);
        Assert.Equal(201, ((ObjectResult)created).StatusCode);
        Assert.Equal([Roles.User], tokens.Roles);
        Tokens(await LoginAsync("eva@test.com"));

        foreach (var (email, password, field) in new[] { ("eva@test.com", "Passw0rd!", "Email"), ("new@test.com", "short", "Password") })
        {
            var failed = await WithControllerAsync(c => c.Register(
                new RegisterViewModel { FirstName = "A", LastName = "B", Email = email, Password = password, ConfirmPassword = password }, CancellationToken.None));
            var problem = Assert.IsType<ValidationProblemDetails>(Assert.IsType<ObjectResult>(failed).Value);
            Assert.Contains(field, problem.Errors.Keys);
        }
    }

    [Fact]
    public async Task Refresh_IssuesNewTokensAndTheUsedRefreshTokenStopsWorking()
    {
        var first = Tokens(await LoginAsync());

        var second = Tokens(await WithControllerAsync(c => c.Refresh(new RefreshTokenRequestDto { RefreshToken = first.RefreshToken }, CancellationToken.None)));

        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        var replay = await WithControllerAsync(c => c.Refresh(new RefreshTokenRequestDto { RefreshToken = first.RefreshToken }, CancellationToken.None));
        Assert.Equal(401, Assert.IsType<ObjectResult>(replay).StatusCode);
        Tokens(await WithControllerAsync(c => c.Refresh(new RefreshTokenRequestDto { RefreshToken = second.RefreshToken }, CancellationToken.None)));
    }

    [Fact]
    public async Task Login_ReplacesThePreviousRefreshToken()
    {
        var first = Tokens(await LoginAsync());
        Tokens(await LoginAsync());

        var result = await WithControllerAsync(c => c.Refresh(new RefreshTokenRequestDto { RefreshToken = first.RefreshToken }, CancellationToken.None));

        Assert.Equal(401, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("no-separator")]
    [InlineData(".abc")]
    [InlineData("u1.wrong-secret")]
    [InlineData("unknown-user.abc")]
    public async Task Refresh_RejectsMalformedAndUnknownTokens(string refreshToken)
    {
        var result = await WithControllerAsync(c => c.Refresh(new RefreshTokenRequestDto { RefreshToken = refreshToken }, CancellationToken.None));

        Assert.Equal(401, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task Refresh_RejectsAnExpiredRefreshToken()
    {
        var tokens = Tokens(await LoginAsync());
        _now = Start.AddDays(Jwt.RefreshTokenDays).AddMinutes(1);

        var result = await WithControllerAsync(c => c.Refresh(new RefreshTokenRequestDto { RefreshToken = tokens.RefreshToken }, CancellationToken.None));

        Assert.Equal(401, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task StoredRefreshToken_IsOnlyAHash()
    {
        var tokens = Tokens(await LoginAsync());

        using var scope = _provider.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().UserTokens.SingleAsync();

        Assert.DoesNotContain(tokens.RefreshToken.Split('.')[1], stored.Value);
    }

    [Fact]
    public void JwtOptions_RejectsAShortKey()
    {
        Assert.Throws<InvalidOperationException>(() => new JwtOptions { Key = "too-short" }.Validate());
        new JwtOptions { Key = new string('k', JwtOptions.MinKeyBytes) }.Validate();
    }
}
