namespace CalendarApp.Application.DTOs;

/// <summary>An option for a dropdown (calendar or category), with its optional color.</summary>
public sealed record LookupItemDto(int Id, string Name, string? Color = null);
