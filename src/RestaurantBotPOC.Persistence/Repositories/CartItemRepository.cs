using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database queries for CartItem entities.
/// </summary>
public class CartItemRepository : GenericRepository<CartItem>, ICartItemRepository
{
    public CartItemRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }
}
