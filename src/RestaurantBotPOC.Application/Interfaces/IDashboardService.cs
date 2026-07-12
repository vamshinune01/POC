using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Dashboard;
using RestaurantBotPOC.Contracts.DTOs.Order;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Service interface for restaurant operations dashboard — aggregating daily summaries,
/// order queues, sales reports, and restaurant availability management.
/// </summary>
public interface IDashboardService
{
    /// <summary>
    /// Retrieves an aggregated operational summary for the specified restaurant today.
    /// Includes order counts by status, total revenue, and current availability state.
    /// </summary>
    Task<ApiResponse<DashboardSummaryDto>> GetSummaryAsync(Guid restaurantId);

    /// <summary>
    /// Retrieves a paginated list of orders for the restaurant order queue.
    /// Optionally filtered by order status string.
    /// </summary>
    Task<PagedResponse<OrderQueueDto>> GetOrderQueueAsync(Guid restaurantId, string? status, int pageNumber, int pageSize);

    /// <summary>
    /// Retrieves complete order detail for a specific order belonging to the restaurant.
    /// Includes customer info, all items with customizations, and payment record.
    /// </summary>
    Task<ApiResponse<OrderDto>> GetOrderDetailAsync(Guid restaurantId, Guid orderId);

    /// <summary>
    /// Retrieves a sales summary for today only for the specified restaurant.
    /// Revenue is computed from Completed orders only.
    /// </summary>
    Task<ApiResponse<SalesSummaryDto>> GetTodaysSalesAsync(Guid restaurantId);

    /// <summary>
    /// Retrieves a sales summary for the specified restaurant over a custom date range.
    /// Revenue is computed from Completed orders only.
    /// </summary>
    Task<ApiResponse<SalesSummaryDto>> GetSalesReportAsync(Guid restaurantId, DateTime fromDate, DateTime toDate);

    /// <summary>
    /// Updates the open/closed availability state of the restaurant.
    /// When closed, new checkout orders will be rejected.
    /// </summary>
    Task<ApiResponse<DashboardSummaryDto>> UpdateAvailabilityAsync(Guid restaurantId, bool isOpen, string? closedMessage);
}
