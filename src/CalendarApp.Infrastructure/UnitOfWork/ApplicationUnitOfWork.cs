namespace CalendarApp.Infrastructure.UnitOfWork;

using CalendarApp.Domain.Interfaces;
using CalendarApp.Infrastructure.Data;
using CalendarApp.Infrastructure.Repositories;

/// <summary>
/// Unit of Work for <see cref="ApplicationDbContext"/>. Repositories are created lazily and share the
/// same context, so one <see cref="UnitOfWork{TContext}.SaveChangesAsync"/> commits all of them.
/// </summary>
public class ApplicationUnitOfWork : UnitOfWork<ApplicationDbContext>, IUnitOfWork
{
    public ApplicationUnitOfWork(ApplicationDbContext context) : base(context)
    {
    }

    public ICalendarRepository Calendars => GetRepository<ICalendarRepository>(c => new CalendarRepository(c));
    public IEventRepository Events => GetRepository<IEventRepository>(c => new EventRepository(c));
    public ICategoryRepository Categories => GetRepository<ICategoryRepository>(c => new CategoryRepository(c));
    public INotificationRepository Notifications => GetRepository<INotificationRepository>(c => new NotificationRepository(c));
    public ICalendarShareRepository CalendarShares => GetRepository<ICalendarShareRepository>(c => new CalendarShareRepository(c));
    public IInvitationRepository Invitations => GetRepository<IInvitationRepository>(c => new InvitationRepository(c));
}
