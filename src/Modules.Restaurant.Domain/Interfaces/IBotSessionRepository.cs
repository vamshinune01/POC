using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to BotSession entities.
/// </summary>
public interface IBotSessionRepository : IGenericRepository<BotSession>
{
    /// <summary>
    /// Retrieves a session by its external platform session identifier.
    /// </summary>
    Task<BotSession?> GetBySessionIdAsync(string sessionId);

    /// <summary>
    /// Retrieves up to maxRows active, non-deleted BotSession rows with no activity since
    /// inactiveSince, across every tenant (bypasses the tenant isolation filter - reserved for the
    /// data-cleanup background job, which has no per-request tenant context). Bounded so a large
    /// backlog cannot trigger one unbounded in-memory load.
    /// </summary>
    Task<IReadOnlyList<BotSession>> FindStaleActiveSessionsAsync(DateTime inactiveSince, int maxRows, CancellationToken cancellationToken = default);
}
