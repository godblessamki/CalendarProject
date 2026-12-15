namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.Common;
using CalendarApp.Application.DTOs;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Interfaces;

public class CategoryService : ICategoryService
{
    private const string DuplicateNameMessage = "A category with this name already exists.";

    private readonly IUnitOfWork _unitOfWork;

    public CategoryService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CategoryViewModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _unitOfWork.Categories.GetAllAsync(cancellationToken);
        return categories.OrderBy(c => c.Name).Select(c => c.ToViewModel()).ToList();
    }

    public async Task<PagedViewModel<CategoryViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default)
    {
        var term = AdminPaging.Term(query.Search);
        var page = await _unitOfWork.Categories.GetPagedAsync(
            c => term == null || c.Name.ToLower().Contains(term),
            q => q.OrderBy(c => c.Name).ThenBy(c => c.Id),
            query.Page,
            AdminPaging.PageSize,
            cancellationToken: cancellationToken);

        return AdminPaging.ToPage(page, query, page.Items.Select(c => c.ToViewModel()));
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetLookupAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _unitOfWork.Categories.GetAllAsync(cancellationToken);
        return categories.OrderBy(c => c.Name).Select(c => c.ToLookup()).ToList();
    }

    public async Task<ServiceResult<CategoryViewModel>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _unitOfWork.Categories.GetByIdAsync(id, cancellationToken);
        return category is null
            ? ServiceResult<CategoryViewModel>.NotFound("The category was not found.")
            : ServiceResult<CategoryViewModel>.Success(category.ToViewModel());
    }

    public async Task<ServiceResult<int>> CreateAsync(CategoryViewModel model, CancellationToken cancellationToken = default)
    {
        if (await _unitOfWork.Categories.GetByNameAsync(model.Name.Trim(), cancellationToken) is not null)
        {
            return ServiceResult<int>.Invalid(DuplicateNameMessage, nameof(CategoryViewModel.Name));
        }

        var category = new Category();
        model.ApplyTo(category);

        await _unitOfWork.Categories.AddAsync(category, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(category.Id);
    }

    public async Task<ServiceResult> UpdateAsync(CategoryViewModel model, CancellationToken cancellationToken = default)
    {
        var category = await _unitOfWork.Categories.GetByIdAsync(model.Id, cancellationToken);
        if (category is null)
        {
            return ServiceResult.NotFound("The category was not found.");
        }

        var sameName = await _unitOfWork.Categories.GetByNameAsync(model.Name.Trim(), cancellationToken);
        if (sameName is not null && sameName.Id != category.Id)
        {
            return ServiceResult.Invalid(DuplicateNameMessage, nameof(CategoryViewModel.Name));
        }

        model.ApplyTo(category);
        _unitOfWork.Categories.Update(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _unitOfWork.Categories.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return ServiceResult.NotFound("The category was not found.");
        }

        _unitOfWork.Categories.Delete(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }
}
