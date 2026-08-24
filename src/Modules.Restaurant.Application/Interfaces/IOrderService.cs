using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Order;

namespace Modules.Restaurant.Application.Interfaces;

/// <summary>
/// Service interface managing customer checkouts and restaurant owner order fulfillment.
/// </summary>
public interface IOrderService
{
    /// <summary>
    /// Transforms an active customer shopping cart into a finalized order and triggers mock payment.
    /// </summary>
    Task<ApiResponse<OrderResponse>> CheckoutAsync(CheckoutRequest request);

    /// <summary>
    /// Retrieves full details of a specific order by its identifier.
    /// </summary>
    Task<ApiResponse<OrderDto>> GetOrderByIdAsync(Guid orderId);

    /// <summary>
    /// Retrieves all orders placed by a customer.
    /// </summary>
    Task<ApiResponse<IReadOnlyList<OrderDto>>> GetCustomerOrdersAsync(Guid restaurantCustomerId);

    /// <summary>
    /// Retrieves all pending orders (New status) in a specific restaurant.
    /// </summary>
    Task<ApiResponse<IReadOnlyList<OrderDto>>> GetPendingOrdersAsync(Guid tenantId);

    /// <summary>
    /// Updates the status of an order, validating state machine transition rules.
    /// </summary>
    Task<ApiResponse<OrderDto>> UpdateOrderStatusAsync(Guid orderId, string status);
}
