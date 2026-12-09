namespace CalendarApp.Web.Extensions;

using CalendarApp.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

/// <summary>Slovak labels of the domain enums for the views.</summary>
public static class EnumLabelExtensions
{
    public static string ToLabel(this RecurrenceType type) => type switch
    {
        RecurrenceType.None => "Neopakuje sa",
        RecurrenceType.Daily => "Každý deň",
        RecurrenceType.Weekly => "Každý týždeň",
        RecurrenceType.Monthly => "Každý mesiac",
        RecurrenceType.Yearly => "Každý rok",
        _ => type.ToString()
    };

    public static string ToLabel(this ShareAccessLevel level) => level switch
    {
        ShareAccessLevel.ReadOnly => "Len na čítanie",
        ShareAccessLevel.ReadWrite => "Čítanie a zápis",
        ShareAccessLevel.Manage => "Správa",
        _ => level.ToString()
    };

    public static string ToLabel(this InvitationStatus status) => status switch
    {
        InvitationStatus.Pending => "Čaká na odpoveď",
        InvitationStatus.Accepted => "Prijaté",
        InvitationStatus.Declined => "Odmietnuté",
        InvitationStatus.Tentative => "Možno",
        _ => status.ToString()
    };

    public static string ToLabel(this NotificationType type) => type switch
    {
        NotificationType.EventReminder => "Pripomienka",
        NotificationType.EventInvitation => "Pozvánka",
        NotificationType.InvitationResponse => "Odpoveď na pozvánku",
        NotificationType.CalendarShared => "Zdieľanie kalendára",
        NotificationType.System => "Systém",
        _ => type.ToString()
    };

    /// <summary>Dropdown options for an enum, labelled by <paramref name="label"/>.</summary>
    public static IEnumerable<SelectListItem> ToSelectList<TEnum>(TEnum selected, Func<TEnum, string> label)
        where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>().Select(v => new SelectListItem(label(v), Convert.ToInt32(v).ToString(), EqualityComparer<TEnum>.Default.Equals(v, selected)));
}
