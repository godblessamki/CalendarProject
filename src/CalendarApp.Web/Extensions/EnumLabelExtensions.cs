namespace CalendarApp.Web.Extensions;

using CalendarApp.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

/// <summary>English labels of the domain enums for the views.</summary>
public static class EnumLabelExtensions
{
    public static string ToLabel(this RecurrenceType type) => type switch
    {
        RecurrenceType.None => "Neopakuje sa",
        RecurrenceType.Daily => "Every day",
        RecurrenceType.Weekly => "Every week",
        RecurrenceType.Monthly => "Every month",
        RecurrenceType.Yearly => "Every year",
        _ => type.ToString()
    };

    public static string ToLabel(this ShareAccessLevel level) => level switch
    {
        ShareAccessLevel.ReadOnly => "Read only",
        ShareAccessLevel.ReadWrite => "Read and write",
        ShareAccessLevel.Manage => "Manage",
        _ => level.ToString()
    };

    public static string ToLabel(this InvitationStatus status) => status switch
    {
        InvitationStatus.Pending => "Awaiting reply",
        InvitationStatus.Accepted => "Accepted",
        InvitationStatus.Declined => "Declined",
        InvitationStatus.Tentative => "Maybe",
        _ => status.ToString()
    };

    public static string ToLabel(this NotificationType type) => type switch
    {
        NotificationType.EventReminder => "Pripomienka",
        NotificationType.EventInvitation => "Invitation",
        NotificationType.InvitationResponse => "Invitation reply",
        NotificationType.CalendarShared => "Calendar share",
        NotificationType.System => "System",
        _ => type.ToString()
    };

    /// <summary>Dropdown options for an enum, labelled by <paramref name="label"/>.</summary>
    public static IEnumerable<SelectListItem> ToSelectList<TEnum>(TEnum selected, Func<TEnum, string> label)
        where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>().Select(v => new SelectListItem(label(v), Convert.ToInt32(v).ToString(), EqualityComparer<TEnum>.Default.Equals(v, selected)));
}
