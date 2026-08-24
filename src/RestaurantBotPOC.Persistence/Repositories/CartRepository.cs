using Microsoft.EntityFrameworkCore;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database queries for Cart entities.
/// </summary>
public class CartRepository : GenericRepository<Cart>, ICartRepository
{
    public CartRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<Cart?> GetByCustomerIdWithDetailsAsync(Guid restaurantCustomerId)
    {
        return await DbSet
            .Include(c => c.CartItems)
                .ThenInclude(ci => ci.MenuItem)
            .Include(c => c.CartItems)
                .ThenInclude(ci => ci.SpiceLevel)
            .Include(c => c.CartItems)
                .ThenInclude(ci => ci.CartItemAddOns)
                    .ThenInclude(cia => cia.AddOn)
            .FirstOrDefaultAsync(c => c.RestaurantCustomerId == restaurantCustomerId && !c.IsDeleted);
    }
}
