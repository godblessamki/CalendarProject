namespace CalendarApp.Web.Controllers.Api;

using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using Microsoft.AspNetCore.Mvc;

/// <summary>The event categories (read-only; they are managed in the Admin Area).</summary>
[Route("api/categories")]
public class CategoriesApiController : ApiControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesApiController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    // GET: /api/categories
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryViewModel>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _categoryService.GetAllAsync(cancellationToken));

    // GET: /api/categories/3
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetByIdAsync(id, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : Failure(result);
    }
}
