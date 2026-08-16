using System.Linq.Expressions;
using RestaurantBotPOC.Platform.Core.Common;

namespace RestaurantBotPOC.Platform.Core.Interfaces;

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
    /// Retrieves entities matching a predicate while bypassing the tenant isolation query filter.
    /// Reserved for legitimate cases where the tenant is not yet known and must be resolved from
    /// this query itself (e.g. dialed-number-to-tenant routing, bot credential lookup). The
    /// predicate must include its own correctness conditions (e.g. IsDeleted) since global
    /// filters are bypassed entirely, not just the tenant filter.
    /// </summary>
    Task<IReadOnlyList<T>> FindIgnoringTenantScopeAsync(Expression<Func<T, bool>> predicate);

    /// <summary>
    /// Physically deletes entities matching a predicate while bypassing both the tenant isolation
    /// filter and the soft-delete rewrite that SaveChangesAsync normally applies - a genuine hard
    /// delete via EF Core's ExecuteDelete, not tracked or interceptable. Reserved for cleanup jobs
    /// with no tenant context that must purge across every tenant. The predicate must include its
    /// own correctness conditions, same rule as FindIgnoringTenantScopeAsync.
    /// </summary>
    Task<int> ExecuteDeleteIgnoringTenantScopeAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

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
