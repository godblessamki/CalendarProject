namespace CalendarApp.Application.ViewModels;

/// <summary>A user account (Admin Area list and detail). Never carries the password hash.</summary>
public class AdminUserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = [];

    public string FullName => $"{FirstName} {LastName}".Trim() is { Length: > 0 } name ? name : Email;
}
