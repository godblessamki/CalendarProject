namespace CalendarApp.Application.DTOs;

/// <summary>Minimal user data for display (names next to shares, invitations, owners).</summary>
public sealed record UserSummaryDto(string Id, string Email, string FirstName, string LastName, string? ProfileImagePath = null)
{
    public string FullName => $"{FirstName} {LastName}".Trim() is { Length: > 0 } name ? name : Email;
}
