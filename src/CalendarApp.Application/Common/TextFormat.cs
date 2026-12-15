namespace CalendarApp.Application.Common;

using System.Globalization;

/// <summary>Text helpers shared by the services: English date formats and trimming of optional form fields.</summary>
internal static class TextFormat
{
    public static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    /// <summary>An event's start in notification texts, e.g. "Dec 24, 2026 18:00".</summary>
    public static string EventDateTime(DateTime value) => value.ToString("MMM d, yyyy HH:mm", English);

    /// <summary>The trimmed text, or null when it is empty or whitespace.</summary>
    public static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
