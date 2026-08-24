using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to CartItem entities.
/// </summary>
public interface ICartItemRepository : IGenericRepository<CartItem>
{
}
