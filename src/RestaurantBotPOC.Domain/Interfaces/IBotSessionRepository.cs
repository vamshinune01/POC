using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to BotSession entities.
/// </summary>
public interface IBotSessionRepository : IGenericRepository<BotSession>
{
    /// <summary>
    /// Retrieves a session by its external platform session identifier.
    /// </summary>
    Task<BotSession?> GetBySessionIdAsync(string sessionId);
}
