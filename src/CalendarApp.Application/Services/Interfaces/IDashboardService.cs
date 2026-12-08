namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.ViewModels;

/// <summary>Builds the signed-in user's dashboard.</summary>
public interface IDashboardService
{
    Task<DashboardViewModel> GetDashboardAsync(string userId, CancellationToken cancellationToken = default);
}
