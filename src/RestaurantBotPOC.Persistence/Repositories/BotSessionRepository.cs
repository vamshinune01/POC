using Microsoft.EntityFrameworkCore;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Interfaces;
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
            .Include(s => s.Tenant)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId && !s.IsDeleted);
    }
}
