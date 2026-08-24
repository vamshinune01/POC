using Microsoft.EntityFrameworkCore;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database read/write queries for SpiceLevel entities.
/// </summary>
public class SpiceLevelRepository : GenericRepository<SpiceLevel>, ISpiceLevelRepository
{
    public SpiceLevelRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<bool> IsReferencedAsync(Guid spiceLevelId)
    {
        return await Context.MenuItemSpiceLevels
            .AnyAsync(ms => ms.SpiceLevelId == spiceLevelId);
    }
}
