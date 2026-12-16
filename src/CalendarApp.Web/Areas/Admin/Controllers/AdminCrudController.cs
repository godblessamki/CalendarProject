namespace CalendarApp.Web.Areas.Admin.Controllers;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Details, create, edit and delete actions shared by the Admin controllers of one entity. A derived controller adds its
/// own <c>Index</c> (and the <c>Create</c> GET, which differs per entity) and names the entity for log and status messages.
/// </summary>
public abstract class AdminCrudController<TForm, TDetail> : AdminControllerBase
    where TForm : class
{
    private readonly IAdminCrudService<TForm, TDetail> _service;
    private readonly ILogger _logger;

    protected AdminCrudController(IAdminCrudService<TForm, TDetail> service, ILogger logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>Lower-case singular name of the entity, e.g. <c>calendar</c>.</summary>
    protected abstract string EntityName { get; }

    protected abstract int IdOf(TForm model);

    /// <summary>Name shown in the status message ("Calendar “X” was created."); <c>null</c> gives "The calendar was created.".</summary>
    protected virtual string? LabelOf(TForm model) => null;

    /// <summary>Extra context for the creation log entry.</summary>
    protected virtual string DescribeForLog(TForm model) => string.Empty;

    /// <summary>Refills the lookups of the create form before it is shown again.</summary>
    protected virtual Task PrepareCreateFormAsync(TForm model, CancellationToken cancellationToken) => Task.CompletedTask;

    // GET: /Admin/{Entity}/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _service.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/{Entity}/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TForm model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await _service.CreateAsync(model, cancellationToken);
            if (result.Succeeded)
            {
                _logger.LogInformation("User {UserName} created {Entity} {EntityId} {Description}", User.Identity?.Name, EntityName, result.Value, DescribeForLog(model));
                SetSuccessMessage(StatusMessage(model, "created"));
                return RedirectToAction(nameof(Details), new { id = result.Value });
            }

            result.AddToModelState(ModelState);
        }

        await PrepareCreateFormAsync(model, cancellationToken);
        return View(model);
    }

    // GET: /Admin/{Entity}/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var result = await _service.GetForEditAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/{Entity}/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TForm model, CancellationToken cancellationToken)
    {
        if (id != IdOf(model))
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _service.UpdateAsync(model, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Status != ServiceResultStatus.Invalid)
            {
                return result.ToFailureResult(this);
            }

            result.AddToModelState(ModelState);
            return View(model);
        }

        _logger.LogInformation("User {UserName} updated {Entity} {EntityId}", User.Identity?.Name, EntityName, id);
        SetSuccessMessage(StatusMessage(model, "updated"));
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Admin/{Entity}/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _service.GetDetailAsync(id, cancellationToken);
        return result.Succeeded ? View(result.Value) : result.ToFailureResult(this);
    }

    // POST: /Admin/{Entity}/Delete/5
    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await _service.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            _logger.LogWarning("User {UserName} failed to delete {Entity} {EntityId}: {Status}", User.Identity?.Name, EntityName, id, result.Status);
            return result.ToFailureResult(this);
        }

        _logger.LogInformation("User {UserName} deleted {Entity} {EntityId}", User.Identity?.Name, EntityName, id);
        SetSuccessMessage($"The {EntityName} was deleted.");
        return RedirectToAction("Index");
    }

    private string StatusMessage(TForm model, string verb)
    {
        var label = LabelOf(model);
        return label is null
            ? $"The {EntityName} was {verb}."
            : $"{char.ToUpperInvariant(EntityName[0])}{EntityName[1..]} “{label}” was {verb}.";
    }
}
