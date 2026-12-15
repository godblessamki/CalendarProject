namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.Services.Interfaces;

internal static class UserServiceExtensions
{
    /// <summary>The user's full name for a notification text; "A user" when the user is unknown.</summary>
    public static async Task<string> GetNameForMessageAsync(this IUserService userService, string userId, CancellationToken cancellationToken)
    {
        var users = await userService.GetUserSummariesAsync([userId], cancellationToken);
        return users.GetValueOrDefault(userId)?.FullName ?? "A user";
    }
}
