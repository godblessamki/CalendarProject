namespace CalendarApp.Tests.TestHelpers;

using CalendarApp.Application.Services.Implementations;
using CalendarApp.Infrastructure.Data;
using CalendarApp.Infrastructure.UnitOfWork;

/// <summary>
/// Base for service tests: real services over the real Unit of Work and repositories on SQLite in-memory.
/// Arrange, act and assert each use their own context, so results are read back from the database.
/// </summary>
public abstract class ServiceTestBase : IAsyncLifetime, IDisposable
{
    protected static readonly DateTime Now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

    protected ServiceTestBase()
    {
        Database = new TestDatabase();
    }

    protected TestDatabase Database { get; }
    protected TimeProvider Clock { get; } = new FixedTimeProvider(Now);

    public Task InitializeAsync() => Database.SeedUsersAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => Database.Dispose();

    /// <summary>Runs <paramref name="action"/> against the database in a fresh context and saves it.</summary>
    protected async Task ArrangeAsync(Action<ApplicationDbContext> action)
    {
        await using var context = Database.CreateContext();
        action(context);
        await context.SaveChangesAsync();
    }

    protected async Task<T> QueryAsync<T>(Func<ApplicationDbContext, Task<T>> query)
    {
        await using var context = Database.CreateContext();
        return await query(context);
    }

    /// <summary>A set of services sharing one context, like one HTTP request.</summary>
    protected sealed class Services : IDisposable
    {
        public Services(ApplicationDbContext context, TimeProvider clock)
        {
            Context = context;
            var unitOfWork = new ApplicationUnitOfWork(context);
            var users = new FakeUserService(context);

            Calendars = new CalendarService(unitOfWork, users, clock);
            Events = new EventService(unitOfWork, users, clock);
            Categories = new CategoryService(unitOfWork);
            Shares = new CalendarShareService(unitOfWork, users, clock);
            Invitations = new InvitationService(unitOfWork, users, clock);
            Notifications = new NotificationService(unitOfWork, clock);
            AdminCalendars = new AdminCalendarService(unitOfWork, users, clock);
            AdminEvents = new AdminEventService(unitOfWork, users, clock);
            AdminNotifications = new AdminNotificationService(unitOfWork, users, clock);
            AdminStatistics = new AdminStatisticsService(unitOfWork, users, clock);
        }

        public ApplicationDbContext Context { get; }
        public CalendarService Calendars { get; }
        public EventService Events { get; }
        public CategoryService Categories { get; }
        public CalendarShareService Shares { get; }
        public InvitationService Invitations { get; }
        public NotificationService Notifications { get; }
        public AdminCalendarService AdminCalendars { get; }
        public AdminEventService AdminEvents { get; }
        public AdminNotificationService AdminNotifications { get; }
        public AdminStatisticsService AdminStatistics { get; }

        public void Dispose() => Context.Dispose();
    }

    protected Services CreateServices() => new(Database.CreateContext(), Clock);
}
