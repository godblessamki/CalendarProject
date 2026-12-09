namespace CalendarApp.Domain.Interfaces;

/// <summary>One page of a query plus the total number of matching rows (for pagers).</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount);
