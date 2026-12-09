namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>Management of the global event categories (Admin and Manager).</summary>
public class CategoriesController : AdminControllerBase
{
    private readonly ICategoryService _categoryService;
    private readonly ILogger<CategoriesController> _logger;

    public CategoriesController(ICategoryService categoryService, ILogger<CategoriesController> logger)
    {
        _categoryService = categoryService;
        _logger = logger;
    }

    // GET: /Admin/Categories
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminListQuery query, CancellationToken cancellationToken)
    {
        return View(await _categoryService.GetPagedAsync(query, cancellationToken));
    }

    // GET: /Admin/Categories/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetByIdAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // GET: /Admin/Categories/Create
    [HttpGet]
    public IActionResult Create() => View(new CategoryViewModel());

    // POST: /Admin/Categories/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _categoryService.CreateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} created category {CategoryId} ({CategoryName})", User.Identity?.Name, result.Value, model.Name);
        SetSuccessMessage($"Kategória „{model.Name}“ bola vytvorená.");
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Categories/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetByIdAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Categories/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _categoryService.UpdateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} updated category {CategoryId}", User.Identity?.Name, id);
        SetSuccessMessage($"Kategória „{model.Name}“ bola upravená.");
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Categories/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetByIdAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/Categories/Delete/5
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to delete category {CategoryId}: {Status}", User.Identity?.Name, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} deleted category {CategoryId}", User.Identity?.Name, id);
        SetSuccessMessage("Kategória bola zmazaná.");
        return RedirectToAction(nameof(Index));
    }
}
