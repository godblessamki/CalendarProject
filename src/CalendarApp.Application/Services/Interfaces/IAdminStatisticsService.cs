namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.ViewModels;

/// <summary>Counts and latest items for the Admin Area dashboard.</summary>
public interface IAdminStatisticsService
{
    Task<AdminDashboardViewModel> GetAsync(CancellationToken cancellationToken = default);
}
