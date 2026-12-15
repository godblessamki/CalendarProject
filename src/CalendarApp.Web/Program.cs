using CalendarApp.Application;
using CalendarApp.Infrastructure;
using CalendarApp.Infrastructure.Data;
using CalendarApp.Web.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.DataAnnotations;
using System.Text.Json.Serialization;
using Serilog;

// Bootstrap logger for startup errors; replaced by the configured logger once the host is built.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Logging (Serilog, configured in the "Serilog" section of appsettings.json)
    builder.Services.AddSerilog((services, configuration) => configuration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // Layers: Infrastructure (database, Identity, Unit of Work) and Application (services).
    // Program.cs is the only place in the Web project that references Infrastructure.
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddFileStorage(builder.Environment.WebRootPath);
    builder.Services.AddApplicationServices();

    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });

    // Every endpoint requires a signed-in user unless it says [AllowAnonymous] (Home, Login, Register, AccessDenied).
    // Roles are required with [Authorize(Roles = ...)], e.g. on AdminControllerBase.
    builder.Services.AddAuthorization(options =>
    {
        options.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();
    });

    // Client-side validation for our own attributes (DateAfterAttribute).
    builder.Services.AddSingleton<IValidationAttributeAdapterProvider, CustomValidationAttributeAdapterProvider>();

    // Enums travel as names in the Web API (and stay accepted as numbers).
    builder.Services.AddControllersWithViews()
        .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    var app = builder.Build();

    // Migrations, roles and demo data (configured in the "Database" section of appsettings.json).
    var databaseOptions = builder.Configuration.GetSection(DatabaseInitializationOptions.SectionName).Get<DatabaseInitializationOptions>()
        ?? new DatabaseInitializationOptions();
    try
    {
        await DbInitializer.InitializeAsync(app.Services, databaseOptions);
    }
    catch (Exception ex)
    {
        Log.Error(ex, "Database initialization failed; check that the database server is reachable");
    }

    // Configure the HTTP request pipeline.
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();

    app.UseSerilogRequestLogging();

    app.UseRouting();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}
