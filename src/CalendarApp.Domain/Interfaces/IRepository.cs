namespace CalendarApp.Domain.Interfaces;

using System.Linq.Expressions;

/// <summary>
/// Generic repository interface defining standard CRUD operations.
/// Repositories only stage changes; they are persisted by <see cref="IUnitOfWork.SaveChangesAsync"/>.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// One page of the rows matching <paramref name="filter"/> (all rows when null), ordered by <paramref name="orderBy"/>.
    /// <paramref name="page"/> is 1-based; <paramref name="includes"/> are navigation properties to load.
    /// </summary>
    Task<PagedResult<T>> GetPagedAsync(
        Expression<Func<T, bool>>? filter,
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy,
        int page,
        int pageSize,
        IReadOnlyList<Expression<Func<T, object>>>? includes = null,
        CancellationToken cancellationToken = default);

    /// <summary>Number of rows matching <paramref name="filter"/> (all rows when null).</summary>
    Task<int> CountAsync(Expression<Func<T, bool>>? filter = null, CancellationToken cancellationToken = default);

    Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);
    void Update(T entity);
    void Delete(T entity);
}
