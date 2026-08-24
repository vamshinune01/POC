using Microsoft.EntityFrameworkCore;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database read/write queries for AddOn entities.
/// </summary>
public class AddOnRepository : GenericRepository<AddOn>, IAddOnRepository
{
    public AddOnRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<bool> IsReferencedAsync(Guid addOnId)
    {
        return await Context.MenuItemAddOns
            .AnyAsync(ma => ma.AddOnId == addOnId);
    }
}
