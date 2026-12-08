namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;

/// <summary>Creates notification entities; the calling service stages and saves them with its own changes.</summary>
internal static class NotificationFactory
{
    private const int MaxMessageLength = 500;

    public static Notification Create(string userId, NotificationType type, string message, DateTime createdAtUtc, int? eventId = null)
    {
        return new Notification
        {
            UserId = userId,
            Type = type,
            Message = message.Length <= MaxMessageLength ? message : message[..(MaxMessageLength - 1)] + "…",
            CreatedAt = createdAtUtc,
            EventId = eventId,
            IsRead = false
        };
    }
}
