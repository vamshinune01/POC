using Microsoft.EntityFrameworkCore;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database queries for BotSession entities.
/// </summary>
public class BotSessionRepository : GenericRepository<BotSession>, IBotSessionRepository
{
    public BotSessionRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<BotSession?> GetBySessionIdAsync(string sessionId)
    {
        return await DbSet
            .Include(s => s.RestaurantCustomer)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId && !s.IsDeleted);
    }

    public async Task<IReadOnlyList<BotSession>> FindStaleActiveSessionsAsync(DateTime inactiveSince, int maxRows, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .IgnoreQueryFilters()
            .Where(s => s.IsActive && !s.IsDeleted && s.LastActivityDate < inactiveSince)
            .OrderBy(s => s.Id)
            .Take(maxRows)
            .ToListAsync(cancellationToken);
    }
}
