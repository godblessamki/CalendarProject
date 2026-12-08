namespace CalendarApp.Infrastructure.UnitOfWork;

using System.Collections.Concurrent;
using CalendarApp.Domain.Interfaces;
using CalendarApp.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

/// <summary>
/// Generic Unit of Work over one <typeparamref name="TContext"/>. It owns saving and transactions;
/// derived classes expose the repositories of their context. To add another database, create a new
/// DbContext and a subclass <c>UnitOfWork&lt;OtherDbContext&gt;</c> with its own interface.
/// </summary>
/// <typeparam name="TContext">The EF Core context this unit of work commits.</typeparam>
public abstract class UnitOfWork<TContext> : IDisposable, IAsyncDisposable
    where TContext : DbContext
{
    private readonly ConcurrentDictionary<Type, object> _repositories = new();
    private IDbContextTransaction? _transaction;
    private bool _disposed;

    protected UnitOfWork(TContext context)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
    }

    protected TContext Context { get; }

    /// <summary>Returns a cached repository instance created by <paramref name="factory"/>.</summary>
    protected TRepository GetRepository<TRepository>(Func<TContext, TRepository> factory)
        where TRepository : class
    {
        return (TRepository)_repositories.GetOrAdd(typeof(TRepository), _ => factory(Context));
    }

    public IRepository<T> Repository<T>() where T : class
    {
        return GetRepository<IRepository<T>>(context => new Repository<T>(context));
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return Context.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is not null)
        {
            throw new InvalidOperationException("A transaction is already in progress.");
        }

        _transaction = await Context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            throw new InvalidOperationException("No transaction is in progress.");
        }

        try
        {
            await Context.SaveChangesAsync(cancellationToken);
            await _transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await RollbackTransactionAsync(cancellationToken);
            throw;
        }

        await DisposeTransactionAsync();
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            return;
        }

        await _transaction.RollbackAsync(cancellationToken);
        await DisposeTransactionAsync();
        Context.ChangeTracker.Clear();
    }

    private async Task DisposeTransactionAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    // The context itself is owned by the DI container (scoped), so only the transaction is disposed here.
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _transaction?.Dispose();
        _transaction = null;
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        await DisposeTransactionAsync();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
