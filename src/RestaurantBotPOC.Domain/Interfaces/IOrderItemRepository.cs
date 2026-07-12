using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to OrderItem entities.
/// </summary>
public interface IOrderItemRepository : IGenericRepository<OrderItem>
{
}
