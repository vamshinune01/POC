using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to Cart entities.
/// </summary>
public interface ICartRepository : IGenericRepository<Cart>
{
    /// <summary>
    /// Retrieves a customer's cart with all items, menu items, and selected customizations eagerly loaded.
    /// </summary>
    Task<Cart?> GetByCustomerIdWithDetailsAsync(Guid restaurantCustomerId);
}
