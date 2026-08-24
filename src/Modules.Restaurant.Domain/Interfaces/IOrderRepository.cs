using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;
using Modules.Restaurant.Domain.Enums;

namespace Modules.Restaurant.Domain.Interfaces;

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
    Task<IReadOnlyList<Order>> GetPendingOrdersAsync(Guid tenantId);

    /// <summary>
    /// Retrieves all orders placed by a specific customer, sorted newest first.
    /// </summary>
    Task<IReadOnlyList<Order>> GetCustomerOrdersAsync(Guid restaurantCustomerId);

    /// <summary>
    /// Retrieves a paginated and optionally status-filtered list of orders for a restaurant.
    /// Eagerly loads RestaurantCustomer for queue display (name, phone) and OrderItems for count.
    /// </summary>
    Task<(IReadOnlyList<Order> Orders, int TotalCount)> GetByRestaurantWithFilterAsync(
        Guid tenantId, OrderStatus? statusFilter, int pageNumber, int pageSize);

    /// <summary>
    /// Retrieves all orders for a restaurant within the given date range (fromDate inclusive, toDate exclusive).
    /// Used for sales aggregation — does NOT eagerly load all navigation properties.
    /// </summary>
    Task<IReadOnlyList<Order>> GetSalesReportAsync(Guid tenantId, DateTime fromDate, DateTime toDate);
}
