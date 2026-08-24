using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database queries for OrderItem entities.
/// </summary>
public class OrderItemRepository : GenericRepository<OrderItem>, IOrderItemRepository
{
    public OrderItemRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }
}
