namespace CalendarApp.Infrastructure;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Domain.Interfaces;
using CalendarApp.Infrastructure.Authentication;
using CalendarApp.Infrastructure.Data;
using CalendarApp.Infrastructure.Identity;
using CalendarApp.Infrastructure.Repositories;
using CalendarApp.Infrastructure.Storage;
using CalendarApp.Infrastructure.UnitOfWork;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the database (SQL Server), ASP.NET Core Identity, the Unit of Work with repositories and the
    /// Identity-backed Application services. The only place the Web project touches Infrastructure is the call
    /// to this method in <c>Program.cs</c>.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        // JWT bearer for the Web API next to the Identity cookie of the MVC site: the cookie stays the default
        // scheme and only API controllers ask for ApiAuth.Scheme explicitly.
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        jwt.Validate();
        services.AddSingleton(jwt);
        services.AddSingleton<JwtTokenService>();
        services.AddAuthentication()
            .AddJwtBearer(ApiAuth.Scheme, options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = jwt.ToValidationParameters();
            });

        services.AddPersistence();

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IApiAuthService, ApiAuthService>();
        services.AddScoped<IAdminUserService, AdminUserService>();

        return services;
    }

    /// <summary>Registers file storage below <paramref name="webRootPath"/> (the web root, <c>wwwroot</c>) for uploads.</summary>
    public static IServiceCollection AddFileStorage(this IServiceCollection services, string webRootPath)
    {
        services.Configure<FileStorageOptions>(options => options.RootPath = webRootPath);
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        return services;
    }

    /// <summary>
    /// Registers the Unit of Work and the repositories over an already registered <see cref="ApplicationDbContext"/>.
    /// Services should use <see cref="IUnitOfWork"/>; the repositories are registered for direct injection too and,
    /// being scoped, share the same context.
    /// </summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, ApplicationUnitOfWork>();

        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<ICalendarRepository, CalendarRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<ICalendarShareRepository, CalendarShareRepository>();
        services.AddScoped<IInvitationRepository, InvitationRepository>();

        return services;
    }
}
