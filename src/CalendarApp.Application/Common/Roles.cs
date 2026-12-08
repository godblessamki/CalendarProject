namespace CalendarApp.Application.Common;

/// <summary>Names of the application roles (Identity role names).</summary>
public static class Roles
{
    /// <summary>Full rights, including users, roles and application settings.</summary>
    public const string Admin = "Admin";

    /// <summary>Manages client-facing data (calendars, events, categories, shares, invitations), not critical settings.</summary>
    public const string Manager = "Manager";

    /// <summary>Regular user; sees only their own data and data shared with them.</summary>
    public const string User = "User";

    /// <summary>Comma-separated list for <c>[Authorize(Roles = Roles.AdminOrManager)]</c>.</summary>
    public const string AdminOrManager = Admin + "," + Manager;

    public static readonly IReadOnlyList<string> All = [Admin, Manager, User];
}
