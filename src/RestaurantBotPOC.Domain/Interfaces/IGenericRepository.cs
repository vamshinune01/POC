using System.Linq.Expressions;
using RestaurantBotPOC.Domain.Common;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines generic read/write repository operations for entities.
/// </summary>
/// <typeparam name="T">The type of the domain entity, must inherit from BaseEntity.</typeparam>
public interface IGenericRepository<T> where T : BaseEntity
{
    /// <summary>
    /// Retrieves an entity by its unique identifier.
    /// </summary>
    Task<T?> GetByIdAsync(Guid id);

    /// <summary>
    /// Retrieves all entities.
    /// </summary>
    Task<IReadOnlyList<T>> GetAllAsync();

    /// <summary>
    /// Retrieves a list of entities matching a specification predicate.
    /// </summary>
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate);

    /// <summary>
    /// Retrieves a paged lists of entities.
    /// </summary>
    Task<(IReadOnlyList<T> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        string? includeProperties = null);

    /// <summary>
    /// Adds a new entity.
    /// </summary>
    Task AddAsync(T entity);

    /// <summary>
    /// Updates an existing entity.
    /// </summary>
    void Update(T entity);

    /// <summary>
    /// Deletes an entity (typically soft-delete).
    /// </summary>
    void Delete(T entity);
}
