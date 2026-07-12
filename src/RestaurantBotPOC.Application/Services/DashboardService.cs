using AutoMapper;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Dashboard;
using RestaurantBotPOC.Contracts.DTOs.Order;
using RestaurantBotPOC.Domain.Enums;
using RestaurantBotPOC.Domain.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements the restaurant operations dashboard service — aggregating operational
/// summaries, order queues, sales reports, and availability management.
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<DashboardService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DashboardSummaryDto>> GetSummaryAsync(Guid restaurantId)
    {
        var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(restaurantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return ApiResponse<DashboardSummaryDto>.FailureResponse(
                new List<string> { "Restaurant not found." });
        }

        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        // Fetch all orders for this restaurant today in a single query
        var todaysOrders = await _unitOfWork.Orders.GetSalesReportAsync(restaurantId, today, tomorrow);

        var completedOrders = todaysOrders.Where(o => o.OrderStatus == OrderStatus.Completed).ToList();
        var totalSales = completedOrders.Sum(o => o.TotalAmount);

        var summary = new DashboardSummaryDto
        {
            RestaurantId = restaurant.Id,
            RestaurantName = restaurant.Name,
            IsOpen = restaurant.IsOpen,
            ClosedMessage = restaurant.ClosedMessage,
            TotalOrdersToday = todaysOrders.Count,
            NewOrdersCount = todaysOrders.Count(o => o.OrderStatus == OrderStatus.New),
            AcceptedOrdersCount = todaysOrders.Count(o => o.OrderStatus == OrderStatus.Accepted),
            PreparingOrdersCount = todaysOrders.Count(o => o.OrderStatus == OrderStatus.Preparing),
            ReadyForPickupCount = todaysOrders.Count(o => o.OrderStatus == OrderStatus.ReadyForPickup),
            CompletedOrdersCount = completedOrders.Count,
            CancelledOrdersCount = todaysOrders.Count(o => o.OrderStatus == OrderStatus.Cancelled),
            TotalSalesToday = totalSales,
            AverageOrderValue = completedOrders.Count > 0
                ? Math.Round(totalSales / completedOrders.Count, 2)
                : 0m
        };

        _logger.LogInformation(
            "Dashboard Loaded: RestaurantId={RestaurantId}, TotalOrdersToday={TotalOrders}, TotalSales={TotalSales}",
            restaurantId, summary.TotalOrdersToday, summary.TotalSalesToday);

        return ApiResponse<DashboardSummaryDto>.SuccessResponse(summary, "Dashboard summary loaded successfully.");
    }

    /// <inheritdoc />
    public async Task<PagedResponse<OrderQueueDto>> GetOrderQueueAsync(
        Guid restaurantId, string? status, int pageNumber, int pageSize)
    {
        // Validate restaurant exists
        var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(restaurantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return new PagedResponse<OrderQueueDto>
            {
                Success = false,
                Message = "Restaurant not found.",
                Data = new List<OrderQueueDto>()
            };
        }

        // Resolve optional status filter
        OrderStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<OrderStatus>(status, true, out var parsed))
            {
                return new PagedResponse<OrderQueueDto>
                {
                    Success = false,
                    Message = $"Invalid order status filter '{status}'.",
                    Data = new List<OrderQueueDto>()
                };
            }
            statusFilter = parsed;
        }

        var (orders, totalCount) = await _unitOfWork.Orders.GetByRestaurantWithFilterAsync(
            restaurantId, statusFilter, pageNumber, pageSize);

        var dtos = orders.Select(o => new OrderQueueDto
        {
            OrderId = o.Id,
            OrderNumber = o.OrderNumber,
            CustomerName = $"{o.Customer?.FirstName} {o.Customer?.LastName}".Trim(),
            CustomerPhone = o.Customer?.PhoneNumber ?? string.Empty,
            TotalAmount = o.TotalAmount,
            OrderStatus = o.OrderStatus.ToString(),
            CreatedDate = o.CreatedDate,
            PickupTime = o.PickupTime,
            ItemCount = o.OrderItems.Count
        }).ToList();

        _logger.LogInformation(
            "Orders Retrieved: RestaurantId={RestaurantId}, StatusFilter={Status}, Count={Count}, Page={Page}",
            restaurantId, status ?? "All", totalCount, pageNumber);

        return PagedResponse<OrderQueueDto>.PagedSuccessResponse(
            dtos, pageNumber, pageSize, totalCount, "Orders retrieved successfully.");
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OrderDto>> GetOrderDetailAsync(Guid restaurantId, Guid orderId)
    {
        var order = await _unitOfWork.Orders.GetWithDetailsAsync(orderId);
        if (order == null || order.IsDeleted)
        {
            return ApiResponse<OrderDto>.FailureResponse(
                new List<string> { "Order not found." });
        }

        // Enforce restaurant ownership — order must belong to this restaurant
        if (order.RestaurantId != restaurantId)
        {
            _logger.LogWarning(
                "Unauthorized Dashboard Access Attempt: Order {OrderId} does not belong to Restaurant {RestaurantId}",
                orderId, restaurantId);
            return ApiResponse<OrderDto>.FailureResponse(
                new List<string> { "Order does not belong to this restaurant." },
                "Access denied.");
        }

        var dto = _mapper.Map<OrderDto>(order);
        return ApiResponse<OrderDto>.SuccessResponse(dto, "Order details retrieved successfully.");
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalesSummaryDto>> GetTodaysSalesAsync(Guid restaurantId)
    {
        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);
        return await BuildSalesSummaryAsync(restaurantId, today, tomorrow);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalesSummaryDto>> GetSalesReportAsync(
        Guid restaurantId, DateTime fromDate, DateTime toDate)
    {
        // Normalize to start of fromDate and end of toDate (inclusive)
        var from = fromDate.Date;
        var to = toDate.Date.AddDays(1); // exclusive upper bound

        if (from > to)
        {
            return ApiResponse<SalesSummaryDto>.FailureResponse(
                new List<string> { "fromDate must be earlier than or equal to toDate." });
        }

        return await BuildSalesSummaryAsync(restaurantId, from, to);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DashboardSummaryDto>> UpdateAvailabilityAsync(
        Guid restaurantId, bool isOpen, string? closedMessage)
    {
        var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(restaurantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return ApiResponse<DashboardSummaryDto>.FailureResponse(
                new List<string> { "Restaurant not found." });
        }

        restaurant.IsOpen = isOpen;
        restaurant.ClosedMessage = isOpen ? null : closedMessage;
        restaurant.ModifiedDate = DateTime.UtcNow;
        restaurant.ModifiedBy = "DashboardSystem";

        _unitOfWork.Restaurants.Update(restaurant);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation(
            "Restaurant Availability Updated: RestaurantId={RestaurantId}, IsOpen={IsOpen}, Message={Message}",
            restaurantId, isOpen, closedMessage);

        // Return fresh summary after the update
        return await GetSummaryAsync(restaurantId);
    }

    // -----------------------------------------------------------------------
    // Private Helpers
    // -----------------------------------------------------------------------

    private async Task<ApiResponse<SalesSummaryDto>> BuildSalesSummaryAsync(
        Guid restaurantId, DateTime from, DateTime to)
    {
        var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(restaurantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return ApiResponse<SalesSummaryDto>.FailureResponse(
                new List<string> { "Restaurant not found." });
        }

        var orders = await _unitOfWork.Orders.GetSalesReportAsync(restaurantId, from, to);

        var completed = orders.Where(o => o.OrderStatus == OrderStatus.Completed).ToList();
        var totalRevenue = completed.Sum(o => o.TotalAmount);

        var summary = new SalesSummaryDto
        {
            FromDate = from,
            ToDate = to.AddDays(-1), // Convert back to inclusive end date for display
            TotalOrders = orders.Count,
            TotalRevenue = totalRevenue,
            AverageOrderValue = completed.Count > 0
                ? Math.Round(totalRevenue / completed.Count, 2)
                : 0m,
            CompletedOrders = completed.Count,
            CancelledOrders = orders.Count(o => o.OrderStatus == OrderStatus.Cancelled)
        };

        _logger.LogInformation(
            "Sales Report Generated: RestaurantId={RestaurantId}, From={From}, To={To}, Revenue={Revenue}",
            restaurantId, from, to, summary.TotalRevenue);

        return ApiResponse<SalesSummaryDto>.SuccessResponse(summary, "Sales summary generated successfully.");
    }
}
