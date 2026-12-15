namespace CalendarApp.Application;

using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the Application services. <see cref="IUserService"/>, <see cref="IAccountService"/> and the
    /// Unit of Work come from the Infrastructure layer (<c>AddInfrastructure</c>).
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ICalendarService, CalendarService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ICalendarShareService, CalendarShareService>();
        services.AddScoped<IInvitationService, InvitationService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IProfileImageService, ProfileImageService>();

        services.AddScoped<IAdminStatisticsService, AdminStatisticsService>();
        services.AddScoped<IAdminCalendarService, AdminCalendarService>();
        services.AddScoped<IAdminEventService, AdminEventService>();
        services.AddScoped<IAdminNotificationService, AdminNotificationService>();
        services.AddScoped<IAdminShareService, AdminShareService>();
        services.AddScoped<IAdminInvitationService, AdminInvitationService>();

        return services;
    }
}
