namespace CalendarApp.Tests.Infrastructure;

using CalendarApp.Domain.Entities;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

public class UnitOfWorkTests : IAsyncLifetime, IDisposable
{
    private readonly TestDatabase _database = new();

    public Task InitializeAsync() => _database.SeedUsersAsync();
    public Task DisposeAsync() => Task.CompletedTask;
    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task SaveChangesAsync_CommitsChangesFromSeveralRepositoriesAtOnce()
    {
        await using (var context = _database.CreateContext())
        {
            var unitOfWork = new ApplicationUnitOfWork(context);
            var calendar = new Calendar { Name = "Heists", Color = "#112233", OwnerId = TestDatabase.AliceId };
            await unitOfWork.Calendars.AddAsync(calendar);
            await unitOfWork.Categories.AddAsync(new Category { Name = "Meeting", Color = "#445566" });
            await unitOfWork.Events.AddAsync(new Event
            {
                Title = "Porada",
                Calendar = calendar,
                StartDate = new DateTime(2026, 12, 10, 9, 0, 0),
                EndDate = new DateTime(2026, 12, 10, 10, 0, 0)
            });

            // Nothing is written before SaveChangesAsync.
            await using (var other = _database.CreateContext())
            {
                Assert.Equal(0, await other.Calendars.CountAsync());
            }

            var written = await unitOfWork.SaveChangesAsync();
            Assert.Equal(3, written);
        }

        await using var check = _database.CreateContext();
        Assert.Equal(1, await check.Calendars.CountAsync());
        Assert.Equal(1, await check.Categories.CountAsync());
        Assert.Equal("Heists", (await check.Events.Include(e => e.Calendar).SingleAsync()).Calendar.Name);
    }

    [Fact]
    public async Task Repositories_AreCachedPerUnitOfWork()
    {
        await using var context = _database.CreateContext();
        var unitOfWork = new ApplicationUnitOfWork(context);

        Assert.Same(unitOfWork.Calendars, unitOfWork.Calendars);
        Assert.Same(unitOfWork.Repository<Category>(), unitOfWork.Repository<Category>());
    }

    [Fact]
    public async Task RollbackTransactionAsync_DiscardsSavedChanges()
    {
        await using (var context = _database.CreateContext())
        {
            var unitOfWork = new ApplicationUnitOfWork(context);
            await unitOfWork.BeginTransactionAsync();

            await unitOfWork.Categories.AddAsync(new Category { Name = "Sport", Color = "#000000" });
            await unitOfWork.SaveChangesAsync();

            await unitOfWork.RollbackTransactionAsync();
        }

        await using var check = _database.CreateContext();
        Assert.Equal(0, await check.Categories.CountAsync());
    }

    [Fact]
    public async Task CommitTransactionAsync_PersistsChangesOfSeveralSaves()
    {
        await using (var context = _database.CreateContext())
        {
            var unitOfWork = new ApplicationUnitOfWork(context);
            await unitOfWork.BeginTransactionAsync();

            await unitOfWork.Categories.AddAsync(new Category { Name = "Sport", Color = "#000000" });
            await unitOfWork.SaveChangesAsync();
            await unitOfWork.Repository<Category>().AddAsync(new Category { Name = "Holiday", Color = "#ffffff" });

            await unitOfWork.CommitTransactionAsync();
        }

        await using var check = _database.CreateContext();
        Assert.Equal(2, await check.Categories.CountAsync());
    }

    [Fact]
    public async Task BeginTransactionAsync_Twice_Throws()
    {
        await using var context = _database.CreateContext();
        var unitOfWork = new ApplicationUnitOfWork(context);
        await unitOfWork.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.BeginTransactionAsync());
    }
}
