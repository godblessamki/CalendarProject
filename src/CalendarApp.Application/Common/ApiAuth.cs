namespace CalendarApp.Application.Common;

/// <summary>Names used by the Web API authentication (JWT bearer next to the cookie scheme of the MVC site).</summary>
public static class ApiAuth
{
    /// <summary>Authentication scheme of the JWT bearer tokens; API controllers require it explicitly.</summary>
    public const string Scheme = "Bearer";
}
