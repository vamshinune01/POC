using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to Order entities.
/// </summary>
public interface IOrderRepository : IGenericRepository<Order>
{
    /// <summary>
    /// Retrieves a single order with items, customizations, and payment details eagerly loaded.
    /// </summary>
    Task<Order?> GetWithDetailsAsync(Guid id);

    /// <summary>
    /// Retrieves all pending orders (OrderStatus.New) for a specific restaurant.
    /// </summary>
    Task<IReadOnlyList<Order>> GetPendingOrdersAsync(Guid restaurantId);

    /// <summary>
    /// Retrieves all orders placed by a specific customer, sorted newest first.
    /// </summary>
    Task<IReadOnlyList<Order>> GetCustomerOrdersAsync(Guid customerId);
}
