namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Interfaces;

/// <summary>Paging constants and helpers shared by the Admin Area services.</summary>
internal static class AdminPaging
{
    public const int PageSize = 15;

    /// <summary>The search text prepared for a case-insensitive <c>ToLower().Contains(term)</c>; null when empty.</summary>
    public static string? Term(string? search) => string.IsNullOrWhiteSpace(search) ? null : search.Trim().ToLowerInvariant();

    public static PagedViewModel<T> ToPage<TEntity, T>(PagedResult<TEntity> result, AdminListQuery query, IEnumerable<T> items) => new()
    {
        Items = items.ToList(),
        Page = Math.Max(1, query.Page),
        PageSize = PageSize,
        TotalCount = result.TotalCount,
        Search = query.Search
    };
}
