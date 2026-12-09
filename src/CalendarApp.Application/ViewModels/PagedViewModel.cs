namespace CalendarApp.Application.ViewModels;

/// <summary>One page of a list with the search text it was filtered by (Admin Area lists).</summary>
public class PagedViewModel<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int Page { get; init; } = 1;
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public string? Search { get; init; }

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)Math.Max(1, PageSize)));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
