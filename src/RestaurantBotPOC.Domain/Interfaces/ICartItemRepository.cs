using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to CartItem entities.
/// </summary>
public interface ICartItemRepository : IGenericRepository<CartItem>
{
}
