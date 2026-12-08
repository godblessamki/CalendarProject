namespace CalendarApp.Domain.Interfaces;

/// <summary>
/// Unit of Work over the application's data store. All repositories exposed here share one
/// change tracker, so changes staged through several repositories are committed atomically by a
/// single <see cref="SaveChangesAsync"/> call (or inside an explicit transaction).
/// </summary>
public interface IUnitOfWork : IDisposable, IAsyncDisposable
{
    ICalendarRepository Calendars { get; }
    IEventRepository Events { get; }
    ICategoryRepository Categories { get; }
    INotificationRepository Notifications { get; }
    ICalendarShareRepository CalendarShares { get; }
    IInvitationRepository Invitations { get; }

    /// <summary>Generic repository for any entity of this unit of work's context.</summary>
    IRepository<T> Repository<T>() where T : class;

    /// <summary>Persists all staged changes. Returns the number of affected rows.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Starts an explicit transaction for work that needs several <see cref="SaveChangesAsync"/> calls.</summary>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Commits the transaction started by <see cref="BeginTransactionAsync"/>.</summary>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Rolls back the transaction started by <see cref="BeginTransactionAsync"/> and discards tracked changes.</summary>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
