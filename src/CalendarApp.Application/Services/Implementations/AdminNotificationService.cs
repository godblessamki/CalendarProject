namespace CalendarApp.Application.Services.Implementations;

using System.Linq.Expressions;
using CalendarApp.Application.Common;
using CalendarApp.Application.Mapping;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Domain.Interfaces;

public class AdminNotificationService : IAdminNotificationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;
    private readonly TimeProvider _timeProvider;

    public AdminNotificationService(IUnitOfWork unitOfWork, IUserService userService, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _userService = userService;
        _timeProvider = timeProvider;
    }

    public async Task<PagedViewModel<AdminNotificationViewModel>> GetPagedAsync(AdminListQuery query, CancellationToken cancellationToken = default)
    {
        var term = AdminPaging.Term(query.Search);
        var userId = query.UserId;
        var type = query.Type;
        var isRead = query.IsRead;
        Expression<Func<Notification, bool>> filter = n =>
            (term == null || n.Message.ToLower().Contains(term))
            && (userId == null || n.UserId == userId)
            && (type == null || n.Type == type)
            && (isRead == null || n.IsRead == isRead);

        var page = await _unitOfWork.Notifications.GetPagedAsync(
            filter,
            q => q.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id),
            query.Page,
            AdminPaging.PageSize,
            [n => n.Event!],
            cancellationToken);

        var users = await _userService.GetUserSummariesAsync(page.Items.Select(n => n.UserId), cancellationToken);
        return AdminPaging.ToPage(page, query, page.Items.Select(n => n.ToAdminViewModel(users)));
    }

    public async Task<ServiceResult<AdminNotificationViewModel>> GetDetailAsync(int id, CancellationToken cancellationToken = default)
    {
        var page = await _unitOfWork.Notifications.GetPagedAsync(n => n.Id == id, q => q.OrderBy(n => n.Id), 1, 1, [n => n.Event!], cancellationToken);
        var notification = page.Items.FirstOrDefault();
        if (notification is null)
        {
            return ServiceResult<AdminNotificationViewModel>.NotFound("The notification was not found.");
        }

        var users = await _userService.GetUserSummariesAsync([notification.UserId], cancellationToken);
        return ServiceResult<AdminNotificationViewModel>.Success(notification.ToAdminViewModel(users));
    }

    public async Task<ServiceResult<AdminNotificationFormViewModel>> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        var notification = await _unitOfWork.Notifications.GetByIdAsync(id, cancellationToken);
        if (notification is null)
        {
            return ServiceResult<AdminNotificationFormViewModel>.NotFound("The notification was not found.");
        }

        var users = await _userService.GetUserSummariesAsync([notification.UserId], cancellationToken);
        return ServiceResult<AdminNotificationFormViewModel>.Success(notification.ToAdminFormViewModel(users));
    }

    public async Task<ServiceResult<int>> CreateAsync(AdminNotificationFormViewModel model, CancellationToken cancellationToken = default)
    {
        var userId = await _userService.FindUserIdByEmailAsync(model.UserEmail.Trim(), cancellationToken);
        if (userId is null)
        {
            return ServiceResult<int>.Invalid("No user with this e-mail exists.", nameof(AdminNotificationFormViewModel.UserEmail));
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var notification = NotificationFactory.Create(userId, model.Type, model.Message.Trim(), now);
        notification.IsRead = model.IsRead;
        notification.ReadAt = model.IsRead ? now : null;

        await _unitOfWork.Notifications.AddAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(notification.Id);
    }

    public async Task<ServiceResult> UpdateAsync(AdminNotificationFormViewModel model, CancellationToken cancellationToken = default)
    {
        var notification = await _unitOfWork.Notifications.GetByIdAsync(model.Id, cancellationToken);
        if (notification is null)
        {
            return ServiceResult.NotFound("The notification was not found.");
        }

        notification.Message = model.Message.Trim();
        notification.Type = model.Type;
        if (model.IsRead != notification.IsRead)
        {
            notification.IsRead = model.IsRead;
            notification.ReadAt = model.IsRead ? _timeProvider.GetUtcNow().UtcDateTime : null;
        }

        _unitOfWork.Notifications.Update(notification);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var notification = await _unitOfWork.Notifications.GetByIdAsync(id, cancellationToken);
        if (notification is null)
        {
            return ServiceResult.NotFound("The notification was not found.");
        }

        _unitOfWork.Notifications.Delete(notification);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }
}
