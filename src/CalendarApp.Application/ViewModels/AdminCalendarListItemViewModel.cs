namespace CalendarApp.Application.ViewModels;

/// <summary>A calendar row of the Admin Area list.</summary>
public class AdminCalendarListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Color { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public int EventCount { get; set; }
    public int ShareCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
