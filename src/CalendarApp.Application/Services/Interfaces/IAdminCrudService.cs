namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;

/// <summary>
/// The detail, edit, create, update and delete operations every Admin Area service offers next to its own list query.
/// No ownership checks: who may call them is decided by role authorization.
/// </summary>
/// <typeparam name="TForm">The ViewModel of the create/edit form.</typeparam>
/// <typeparam name="TDetail">The ViewModel of the detail page (also shown to confirm a delete).</typeparam>
public interface IAdminCrudService<TForm, TDetail>
{
    Task<ServiceResult<TDetail>> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<TForm>> GetForEditAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(TForm model, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(TForm model, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
