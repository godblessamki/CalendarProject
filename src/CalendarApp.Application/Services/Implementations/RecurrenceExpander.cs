namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Enums;

/// <summary>Expands an event into its concrete occurrences within a date range according to its recurrence.</summary>
internal static class RecurrenceExpander
{
    /// <summary>Safety limit of occurrences produced for one event in one range.</summary>
    private const int MaxOccurrences = 1000;

    /// <summary>
    /// Occurrences (start, end) overlapping [<paramref name="from"/>, <paramref name="to"/>]. Each occurrence keeps the
    /// event's duration. <see cref="Event.RecurrenceEndDate"/> is inclusive by day: no occurrence starts after that day.
    /// </summary>
    public static IEnumerable<(DateTime Start, DateTime End)> Expand(Event ev, DateTime from, DateTime to)
    {
        var duration = ev.EndDate - ev.StartDate;

        if (ev.Recurrence == RecurrenceType.None)
        {
            if (ev.StartDate <= to && ev.EndDate >= from)
            {
                yield return (ev.StartDate, ev.EndDate);
            }

            yield break;
        }

        DateTime? limit = ev.RecurrenceEndDate?.Date.AddDays(1);
        var produced = 0;

        for (var k = FirstCandidateIndex(ev, from - duration); produced < MaxOccurrences; k++)
        {
            var start = Advance(ev.StartDate, ev.Recurrence, k);
            if (start > to || (limit is not null && start >= limit))
            {
                yield break;
            }

            var end = start + duration;
            if (end >= from)
            {
                produced++;
                yield return (start, end);
            }
        }
    }

    private static DateTime Advance(DateTime start, RecurrenceType recurrence, int k) => recurrence switch
    {
        RecurrenceType.Daily => start.AddDays(k),
        RecurrenceType.Weekly => start.AddDays(7 * k),
        // Always offset from the original start so that e.g. the 31st does not drift to the 28th for good.
        RecurrenceType.Monthly => start.AddMonths(k),
        RecurrenceType.Yearly => start.AddYears(k),
        _ => throw new ArgumentOutOfRangeException(nameof(recurrence), recurrence, null)
    };

    /// <summary>Skips occurrences that certainly start before <paramref name="earliestStart"/> (a safe underestimate).</summary>
    private static int FirstCandidateIndex(Event ev, DateTime earliestStart)
    {
        if (earliestStart <= ev.StartDate)
        {
            return 0;
        }

        var index = ev.Recurrence switch
        {
            RecurrenceType.Daily => (int)Math.Floor((earliestStart - ev.StartDate).TotalDays),
            RecurrenceType.Weekly => (int)Math.Floor((earliestStart - ev.StartDate).TotalDays / 7),
            RecurrenceType.Monthly => ((earliestStart.Year - ev.StartDate.Year) * 12) + earliestStart.Month - ev.StartDate.Month - 1,
            RecurrenceType.Yearly => earliestStart.Year - ev.StartDate.Year - 1,
            _ => 0
        };

        return Math.Max(0, index);
    }
}
