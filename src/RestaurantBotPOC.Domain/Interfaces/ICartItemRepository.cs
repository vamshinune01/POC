using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to CartItem entities.
/// </summary>
public interface ICartItemRepository : IGenericRepository<CartItem>
{
}
