using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to OrderItem entities.
/// </summary>
public interface IOrderItemRepository : IGenericRepository<OrderItem>
{
}
