namespace CalendarApp.Web.Extensions;

using CalendarApp.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

/// <summary>Slovak labels of <see cref="RecurrenceType"/> for the views.</summary>
public static class RecurrenceTypeExtensions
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

    public static IEnumerable<SelectListItem> ToSelectList(RecurrenceType selected) =>
        Enum.GetValues<RecurrenceType>().Select(t => new SelectListItem(t.ToLabel(), ((int)t).ToString(), t == selected));
}
