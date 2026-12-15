namespace CalendarApp.Application.ViewModels;

using CalendarApp.Domain.Enums;

/// <summary>A calendar share of any user (Admin Area list and detail).</summary>
public class AdminShareViewModel
{
    public int Id { get; set; }
    public int CalendarId { get; set; }
    public string CalendarName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public ShareAccessLevel AccessLevel { get; set; }
    public DateTime SharedAt { get; set; }
    public bool IsAccepted { get; set; }
}
