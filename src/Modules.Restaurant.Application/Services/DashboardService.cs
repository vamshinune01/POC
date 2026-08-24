using AutoMapper;
using Microsoft.Extensions.Logging;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Dashboard;
using Modules.Restaurant.Contracts.DTOs.Order;
using Modules.Restaurant.Domain.Enums;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Implements the restaurant operations dashboard service — aggregating operational
/// summaries, order queues, sales reports, and availability management.
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly IRestaurantUnitOfWork _unitOfWork;
    private readonly ITenantRepository _tenantRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(
        IRestaurantUnitOfWork unitOfWork,
        ITenantRepository tenantRepository,
        IMapper mapper,
        ILogger<DashboardService> logger)
    {
        _unitOfWork = unitOfWork;
        _tenantRepository = tenantRepository;
        _mapper = mapper;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DashboardSummaryDto>> GetSummaryAsync(Guid tenantId)
    {
        var restaurant = await _tenantRepository.GetByIdAsync(tenantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return ApiResponse<DashboardSummaryDto>.FailureResponse(
                new List<string> { "Tenant not found." });
        }

        var settings = (await _unitOfWork.RestaurantTenantSettings.FindAsync(s => s.TenantId == tenantId)).FirstOrDefault();

        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        // Fetch all orders for this restaurant today in a single query
        var todaysOrders = await _unitOfWork.Orders.GetSalesReportAsync(tenantId, today, tomorrow);

        var completedOrders = todaysOrders.Where(o => o.OrderStatus == OrderStatus.Completed).ToList();
        var totalSales = completedOrders.Sum(o => o.TotalAmount);

        var summary = new DashboardSummaryDto
        {
            TenantId = restaurant.Id,
            RestaurantName = restaurant.Name,
            IsOpen = settings?.IsOpen ?? true,
            ClosedMessage = settings?.ClosedMessage,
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
            "Dashboard Loaded: TenantId={TenantId}, TotalOrdersToday={TotalOrders}, TotalSales={TotalSales}",
            tenantId, summary.TotalOrdersToday, summary.TotalSalesToday);

        return ApiResponse<DashboardSummaryDto>.SuccessResponse(summary, "Dashboard summary loaded successfully.");
    }

    /// <inheritdoc />
    public async Task<PagedResponse<OrderQueueDto>> GetOrderQueueAsync(
        Guid tenantId, string? status, int pageNumber, int pageSize)
    {
        // Validate restaurant exists
        var restaurant = await _tenantRepository.GetByIdAsync(tenantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return new PagedResponse<OrderQueueDto>
            {
                Success = false,
                Message = "Tenant not found.",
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
            tenantId, statusFilter, pageNumber, pageSize);

        var dtos = orders.Select(o => new OrderQueueDto
        {
            OrderId = o.Id,
            OrderNumber = o.OrderNumber,
            CustomerName = $"{o.RestaurantCustomer?.FirstName} {o.RestaurantCustomer?.LastName}".Trim(),
            CustomerPhone = o.RestaurantCustomer?.PhoneNumber ?? string.Empty,
            TotalAmount = o.TotalAmount,
            OrderStatus = o.OrderStatus.ToString(),
            CreatedDate = o.CreatedDate,
            PickupTime = o.PickupTime,
            ItemCount = o.OrderItems.Count
        }).ToList();

        _logger.LogInformation(
            "Orders Retrieved: TenantId={TenantId}, StatusFilter={Status}, Count={Count}, Page={Page}",
            tenantId, status ?? "All", totalCount, pageNumber);

        return PagedResponse<OrderQueueDto>.PagedSuccessResponse(
            dtos, pageNumber, pageSize, totalCount, "Orders retrieved successfully.");
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OrderDto>> GetOrderDetailAsync(Guid tenantId, Guid orderId)
    {
        var order = await _unitOfWork.Orders.GetWithDetailsAsync(orderId);
        if (order == null || order.IsDeleted)
        {
            return ApiResponse<OrderDto>.FailureResponse(
                new List<string> { "Order not found." });
        }

        // Enforce restaurant ownership — order must belong to this restaurant
        if (order.TenantId != tenantId)
        {
            _logger.LogWarning(
                "Unauthorized Dashboard Access Attempt: Order {OrderId} does not belong to Tenant {TenantId}",
                orderId, tenantId);
            return ApiResponse<OrderDto>.FailureResponse(
                new List<string> { "Order does not belong to this restaurant." },
                "Access denied.");
        }

        var dto = _mapper.Map<OrderDto>(order);
        return ApiResponse<OrderDto>.SuccessResponse(dto, "Order details retrieved successfully.");
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalesSummaryDto>> GetTodaysSalesAsync(Guid tenantId)
    {
        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);
        return await BuildSalesSummaryAsync(tenantId, today, tomorrow);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalesSummaryDto>> GetSalesReportAsync(
        Guid tenantId, DateTime fromDate, DateTime toDate)
    {
        // Normalize to start of fromDate and end of toDate (inclusive)
        var from = fromDate.Date;
        var to = toDate.Date.AddDays(1); // exclusive upper bound

        if (from > to)
        {
            return ApiResponse<SalesSummaryDto>.FailureResponse(
                new List<string> { "fromDate must be earlier than or equal to toDate." });
        }

        return await BuildSalesSummaryAsync(tenantId, from, to);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DashboardSummaryDto>> UpdateAvailabilityAsync(
        Guid tenantId, bool isOpen, string? closedMessage)
    {
        var restaurant = await _tenantRepository.GetByIdAsync(tenantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return ApiResponse<DashboardSummaryDto>.FailureResponse(
                new List<string> { "Tenant not found." });
        }

        var settings = (await _unitOfWork.RestaurantTenantSettings.FindAsync(s => s.TenantId == tenantId)).FirstOrDefault();
        if (settings == null)
        {
            return ApiResponse<DashboardSummaryDto>.FailureResponse(
                new List<string> { "Tenant not found." });
        }

        settings.IsOpen = isOpen;
        settings.ClosedMessage = isOpen ? null : closedMessage;
        settings.ModifiedDate = DateTime.UtcNow;
        settings.ModifiedBy = "DashboardSystem";

        _unitOfWork.RestaurantTenantSettings.Update(settings);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation(
            "Tenant Availability Updated: TenantId={TenantId}, IsOpen={IsOpen}, Message={Message}",
            tenantId, isOpen, closedMessage);

        // Return fresh summary after the update
        return await GetSummaryAsync(tenantId);
    }

    // -----------------------------------------------------------------------
    // Private Helpers
    // -----------------------------------------------------------------------

    private async Task<ApiResponse<SalesSummaryDto>> BuildSalesSummaryAsync(
        Guid tenantId, DateTime from, DateTime to)
    {
        var restaurant = await _tenantRepository.GetByIdAsync(tenantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return ApiResponse<SalesSummaryDto>.FailureResponse(
                new List<string> { "Tenant not found." });
        }

        var orders = await _unitOfWork.Orders.GetSalesReportAsync(tenantId, from, to);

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
            "Sales Report Generated: TenantId={TenantId}, From={From}, To={To}, Revenue={Revenue}",
            tenantId, from, to, summary.TotalRevenue);

        return ApiResponse<SalesSummaryDto>.SuccessResponse(summary, "Sales summary generated successfully.");
    }
}
