namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.ViewModels;

/// <summary>Global event categories. Who may change them is decided by role authorization on the controllers.</summary>
public interface ICategoryService
{
    Task<IReadOnlyList<CategoryViewModel>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>A page of categories for the Admin Area; search in the name.</summary>
    Task<PagedViewModel<CategoryViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default);

    /// <summary>Categories for dropdowns.</summary>
    Task<IReadOnlyList<LookupItemDto>> GetLookupAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<CategoryViewModel>> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(CategoryViewModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(CategoryViewModel model, CancellationToken cancellationToken = default);

    /// <summary>Deletes the category; its events keep existing without a category.</summary>
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
