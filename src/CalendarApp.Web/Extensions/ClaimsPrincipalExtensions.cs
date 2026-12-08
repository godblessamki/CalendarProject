namespace CalendarApp.Web.Extensions;

using System.Security.Claims;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id of the signed-in user (the Identity NameIdentifier claim).</summary>
    /// <exception cref="InvalidOperationException">The principal is not signed in.</exception>
    public static string GetUserId(this ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The current user is not signed in.");
    }
}
