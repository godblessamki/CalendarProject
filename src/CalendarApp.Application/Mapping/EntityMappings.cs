namespace CalendarApp.Application.Mapping;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;

/// <summary>Entity ↔ ViewModel mapping (hand-written, no mapping library).</summary>
internal static class EntityMappings
{
    private static string NameOf(IReadOnlyDictionary<string, UserSummaryDto> users, string userId)
        => users.TryGetValue(userId, out var user) ? user.FullName : string.Empty;

    private static string EmailOf(IReadOnlyDictionary<string, UserSummaryDto> users, string userId)
        => users.TryGetValue(userId, out var user) ? user.Email : string.Empty;

    // Calendar

    public static CalendarListItemViewModel ToListItem(this Calendar calendar, CalendarAccess access, IReadOnlyDictionary<string, UserSummaryDto> users) => new()
    {
        Id = calendar.Id,
        Name = calendar.Name,
        Description = calendar.Description,
        Color = calendar.Color,
        OwnerId = calendar.OwnerId,
        OwnerName = NameOf(users, calendar.OwnerId),
        Access = access
    };

    /// <summary>Needs <c>Events</c> loaded; <paramref name="shares"/> are the shares the viewer may see.</summary>
    public static CalendarDetailViewModel ToDetailViewModel(
        this Calendar calendar,
        CalendarAccess access,
        IReadOnlyDictionary<int, Category> categories,
        IEnumerable<CalendarShare> shares,
        IReadOnlyDictionary<string, UserSummaryDto> users)
    {
        var canEdit = access >= CalendarAccess.Write;
        return new CalendarDetailViewModel
        {
            Id = calendar.Id,
            Name = calendar.Name,
            Description = calendar.Description,
            Color = calendar.Color,
            OwnerId = calendar.OwnerId,
            OwnerName = NameOf(users, calendar.OwnerId),
            CreatedAt = calendar.CreatedAt,
            UpdatedAt = calendar.UpdatedAt,
            Access = access,
            Events = calendar.Events
                .OrderBy(e => e.StartDate)
                .Select(e => e.ToViewModel(calendar, e.CategoryId is int categoryId ? categories.GetValueOrDefault(categoryId) : null, canEdit))
                .ToList(),
            Shares = shares
                .OrderBy(s => s.SharedAt)
                .Select(s => s.ToViewModel(calendar, users))
                .ToList()
        };
    }

    public static CalendarFormViewModel ToFormViewModel(this Calendar calendar) => new()
    {
        Id = calendar.Id,
        Name = calendar.Name,
        Description = calendar.Description,
        Color = calendar.Color
    };

    public static void ApplyTo(this CalendarFormViewModel model, Calendar calendar)
    {
        calendar.Name = model.Name.Trim();
        calendar.Description = TextFormat.TrimToNull(model.Description);
        calendar.Color = model.Color;
    }

    public static LookupItemDto ToLookup(this Calendar calendar) => new(calendar.Id, calendar.Name, calendar.Color);

    // Event

    public static EventViewModel ToViewModel(this Event ev, Calendar calendar, Category? category, bool canEdit) => new()
    {
        Id = ev.Id,
        Title = ev.Title,
        Description = ev.Description,
        Location = ev.Location,
        StartDate = ev.StartDate,
        EndDate = ev.EndDate,
        IsAllDay = ev.IsAllDay,
        Recurrence = ev.Recurrence,
        RecurrenceEndDate = ev.RecurrenceEndDate,
        CalendarId = calendar.Id,
        CalendarName = calendar.Name,
        CalendarColor = calendar.Color,
        CategoryId = category?.Id,
        CategoryName = category?.Name,
        CategoryColor = category?.Color,
        CategoryIcon = category?.Icon,
        CanEdit = canEdit
    };

    public static EventEditViewModel ToEditViewModel(this Event ev) => new()
    {
        Id = ev.Id,
        Title = ev.Title,
        Description = ev.Description,
        Location = ev.Location,
        StartDate = ev.StartDate,
        EndDate = ev.EndDate,
        IsAllDay = ev.IsAllDay,
        Recurrence = ev.Recurrence,
        RecurrenceEndDate = ev.RecurrenceEndDate,
        CalendarId = ev.CalendarId,
        CategoryId = ev.CategoryId
    };

    public static void ApplyTo(this EventCreateViewModel model, Event ev)
    {
        ev.Title = model.Title.Trim();
        ev.Description = TextFormat.TrimToNull(model.Description);
        ev.Location = TextFormat.TrimToNull(model.Location);
        ev.StartDate = model.StartDate;
        ev.EndDate = model.EndDate;
        ev.IsAllDay = model.IsAllDay;
        ev.Recurrence = model.Recurrence;
        ev.RecurrenceEndDate = model.Recurrence == RecurrenceType.None ? null : model.RecurrenceEndDate;
        ev.CalendarId = model.CalendarId;
        ev.CategoryId = model.CategoryId;
    }

    public static EventOccurrenceViewModel ToOccurrence(this Event ev, DateTime start, DateTime end) => new()
    {
        EventId = ev.Id,
        Title = ev.Title,
        Location = ev.Location,
        Start = start,
        End = end,
        IsAllDay = ev.IsAllDay,
        IsRecurring = ev.Recurrence != RecurrenceType.None,
        CalendarId = ev.CalendarId,
        CalendarName = ev.Calendar.Name,
        CalendarColor = ev.Calendar.Color,
        CategoryName = ev.Category?.Name,
        CategoryColor = ev.Category?.Color,
        CategoryIcon = ev.Category?.Icon
    };

    // Category

    public static CategoryViewModel ToViewModel(this Category category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Color = category.Color,
        Icon = category.Icon
    };

    public static void ApplyTo(this CategoryViewModel model, Category category)
    {
        category.Name = model.Name.Trim();
        category.Color = model.Color;
        category.Icon = TextFormat.TrimToNull(model.Icon);
    }

    public static LookupItemDto ToLookup(this Category category) => new(category.Id, category.Name, category.Color);

    // Sharing, invitations, notifications

    public static CalendarShareViewModel ToViewModel(this CalendarShare share, Calendar calendar, IReadOnlyDictionary<string, UserSummaryDto> users) => new()
    {
        Id = share.Id,
        CalendarId = calendar.Id,
        CalendarName = calendar.Name,
        CalendarColor = calendar.Color,
        OwnerName = NameOf(users, calendar.OwnerId),
        SharedWithUserId = share.SharedWithUserId,
        SharedWithName = NameOf(users, share.SharedWithUserId),
        SharedWithEmail = EmailOf(users, share.SharedWithUserId),
        AccessLevel = share.AccessLevel,
        IsAccepted = share.IsAccepted,
        SharedAt = share.SharedAt
    };

    public static InvitationViewModel ToViewModel(this Invitation invitation, Event ev, IReadOnlyDictionary<string, UserSummaryDto> users) => new()
    {
        Id = invitation.Id,
        EventId = ev.Id,
        EventTitle = ev.Title,
        EventStart = ev.StartDate,
        EventEnd = ev.EndDate,
        EventLocation = ev.Location,
        InvitedUserId = invitation.InvitedUserId,
        InvitedUserName = NameOf(users, invitation.InvitedUserId),
        InvitedUserEmail = EmailOf(users, invitation.InvitedUserId),
        InvitedByUserId = invitation.InvitedByUserId,
        InvitedByName = NameOf(users, invitation.InvitedByUserId),
        Status = invitation.Status,
        Message = invitation.Message,
        SentAt = invitation.SentAt,
        RespondedAt = invitation.RespondedAt
    };

    public static NotificationViewModel ToViewModel(this Notification notification) => new()
    {
        Id = notification.Id,
        Message = notification.Message,
        Type = notification.Type,
        CreatedAt = notification.CreatedAt,
        IsRead = notification.IsRead,
        ReadAt = notification.ReadAt,
        RemindAt = notification.RemindAt,
        EventId = notification.EventId
    };

    // Admin Area

    /// <summary>Needs <c>Events</c> and <c>Shares</c> loaded for the counts.</summary>
    public static AdminCalendarListItemViewModel ToAdminListItem(this Calendar calendar, IReadOnlyDictionary<string, UserSummaryDto> users) => new()
    {
        Id = calendar.Id,
        Name = calendar.Name,
        Description = calendar.Description,
        Color = calendar.Color,
        OwnerId = calendar.OwnerId,
        OwnerName = NameOf(users, calendar.OwnerId),
        OwnerEmail = EmailOf(users, calendar.OwnerId),
        EventCount = calendar.Events.Count,
        ShareCount = calendar.Shares.Count,
        CreatedAt = calendar.CreatedAt
    };

    public static AdminCalendarFormViewModel ToAdminFormViewModel(this Calendar calendar, IReadOnlyDictionary<string, UserSummaryDto> users) => new()
    {
        Id = calendar.Id,
        Name = calendar.Name,
        Description = calendar.Description,
        Color = calendar.Color,
        OwnerEmail = EmailOf(users, calendar.OwnerId)
    };

    /// <summary>Needs <c>Event</c> loaded for the event title.</summary>
    public static AdminNotificationViewModel ToAdminViewModel(this Notification notification, IReadOnlyDictionary<string, UserSummaryDto> users) => new()
    {
        Id = notification.Id,
        Message = notification.Message,
        Type = notification.Type,
        CreatedAt = notification.CreatedAt,
        IsRead = notification.IsRead,
        ReadAt = notification.ReadAt,
        RemindAt = notification.RemindAt,
        EventId = notification.EventId,
        EventTitle = notification.Event?.Title,
        UserId = notification.UserId,
        UserName = NameOf(users, notification.UserId),
        UserEmail = EmailOf(users, notification.UserId)
    };

    public static AdminNotificationFormViewModel ToAdminFormViewModel(this Notification notification, IReadOnlyDictionary<string, UserSummaryDto> users) => new()
    {
        Id = notification.Id,
        UserEmail = EmailOf(users, notification.UserId),
        Message = notification.Message,
        Type = notification.Type,
        IsRead = notification.IsRead
    };

    /// <summary>Needs <c>Calendar</c> loaded.</summary>
    public static AdminShareViewModel ToAdminViewModel(this CalendarShare share, IReadOnlyDictionary<string, UserSummaryDto> users) => new()
    {
        Id = share.Id,
        CalendarId = share.CalendarId,
        CalendarName = share.Calendar.Name,
        OwnerName = NameOf(users, share.Calendar.OwnerId),
        UserId = share.SharedWithUserId,
        UserName = NameOf(users, share.SharedWithUserId),
        UserEmail = EmailOf(users, share.SharedWithUserId),
        AccessLevel = share.AccessLevel,
        SharedAt = share.SharedAt,
        IsAccepted = share.IsAccepted
    };

    /// <summary>Needs <c>Calendar</c> loaded.</summary>
    public static AdminShareFormViewModel ToAdminFormViewModel(this CalendarShare share, IReadOnlyDictionary<string, UserSummaryDto> users) => new()
    {
        Id = share.Id,
        CalendarId = share.CalendarId,
        CalendarName = share.Calendar.Name,
        UserEmail = EmailOf(users, share.SharedWithUserId),
        AccessLevel = share.AccessLevel,
        IsAccepted = share.IsAccepted
    };

    /// <summary>Needs <c>Event</c> loaded.</summary>
    public static AdminInvitationViewModel ToAdminViewModel(this Invitation invitation, IReadOnlyDictionary<string, UserSummaryDto> users) => new()
    {
        Id = invitation.Id,
        EventId = invitation.EventId,
        EventTitle = invitation.Event.Title,
        EventStart = invitation.Event.StartDate,
        InvitedUserId = invitation.InvitedUserId,
        InvitedUserName = NameOf(users, invitation.InvitedUserId),
        InvitedUserEmail = EmailOf(users, invitation.InvitedUserId),
        InvitedByName = NameOf(users, invitation.InvitedByUserId),
        Status = invitation.Status,
        SentAt = invitation.SentAt,
        RespondedAt = invitation.RespondedAt,
        Message = invitation.Message
    };

    /// <summary>Needs <c>Event</c> loaded.</summary>
    public static AdminInvitationFormViewModel ToAdminFormViewModel(this Invitation invitation, IReadOnlyDictionary<string, UserSummaryDto> users) => new()
    {
        Id = invitation.Id,
        EventId = invitation.EventId,
        EventTitle = invitation.Event.Title,
        UserEmail = EmailOf(users, invitation.InvitedUserId),
        Status = invitation.Status,
        Message = invitation.Message
    };
}
