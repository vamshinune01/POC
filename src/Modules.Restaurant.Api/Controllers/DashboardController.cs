using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Platform.Application.Interfaces;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Dashboard;
using Modules.Restaurant.Contracts.DTOs.Order;
using RestaurantBotPOC.Platform.Core.Interfaces;

using Modules.Restaurant.Api.Filters;

namespace Modules.Restaurant.Api.Controllers;

/// <summary>
/// Tenant Operations Dashboard API.
/// Provides restaurant owners and staff with real-time operational summaries,
/// filtered order queues, sales reports, and availability management.
/// All endpoints require authentication and RestaurantOwner or Admin role.
/// Ownership is enforced — an owner can only access their own restaurant's data.
/// </summary>
[ApiController]
[Route("api/dashboard")]
[AuthorizeTenant(Roles = "RestaurantOwner")]
[Produces("application/json")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IOrderService _orderService;
    private readonly IPlatformUnitOfWork _unitOfWork;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        IDashboardService dashboardService,
        IOrderService orderService,
        IPlatformUnitOfWork unitOfWork,
        ILogger<DashboardController> logger)
    {
        _dashboardService = dashboardService;
        _orderService = orderService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // -----------------------------------------------------------------------
    // GET /api/dashboard/{tenantId}/summary
    // -----------------------------------------------------------------------

    /// <summary>
    /// Returns the current operational summary for a restaurant including order counts
    /// by status, total sales today, and restaurant availability state.
    /// </summary>
    /// <param name="tenantId">The restaurant identifier.</param>
    [HttpGet("{tenantId:guid}/summary")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<DashboardSummaryDto>))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetSummary([FromRoute] Guid tenantId)
    {
        if (!await IsAuthorizedForRestaurant(tenantId))
        {
            return Forbid();
        }

        var result = await _dashboardService.GetSummaryAsync(tenantId);
        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // GET /api/dashboard/{tenantId}/orders
    // -----------------------------------------------------------------------

    /// <summary>
    /// Returns a paginated, optionally status-filtered list of orders in the restaurant queue.
    /// Useful for the order management board.
    /// </summary>
    /// <param name="tenantId">The restaurant identifier.</param>
    /// <param name="status">Optional status filter (New, Accepted, Preparing, ReadyForPickup, Completed, Cancelled).</param>
    /// <param name="pageNumber">Page number (default 1).</param>
    /// <param name="pageSize">Page size (default 20, max 100).</param>
    [HttpGet("{tenantId:guid}/orders")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PagedResponse<OrderQueueDto>))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetOrders(
        [FromRoute] Guid tenantId,
        [FromQuery] string? status = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        if (!await IsAuthorizedForRestaurant(tenantId))
        {
            return Forbid();
        }

        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var result = await _dashboardService.GetOrderQueueAsync(tenantId, status, pageNumber, pageSize);
        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // GET /api/dashboard/{tenantId}/orders/{orderId}
    // -----------------------------------------------------------------------

    /// <summary>
    /// Returns complete order details including customer info, all items with customizations,
    /// add-ons, spice levels, payment record, and current status.
    /// </summary>
    /// <param name="tenantId">The restaurant identifier.</param>
    /// <param name="orderId">The order identifier.</param>
    [HttpGet("{tenantId:guid}/orders/{orderId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<OrderDto>))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetOrderDetail(
        [FromRoute] Guid tenantId,
        [FromRoute] Guid orderId)
    {
        if (!await IsAuthorizedForRestaurant(tenantId))
        {
            return Forbid();
        }

        var result = await _dashboardService.GetOrderDetailAsync(tenantId, orderId);
        if (!result.Success)
        {
            return result.Message == "Access denied."
                ? Forbid()
                : NotFound(result);
        }

        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // GET /api/dashboard/{tenantId}/sales/today
    // -----------------------------------------------------------------------

    /// <summary>
    /// Returns today's aggregated sales summary for the restaurant.
    /// Revenue is calculated from Completed orders only.
    /// </summary>
    /// <param name="tenantId">The restaurant identifier.</param>
    [HttpGet("{tenantId:guid}/sales/today")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<SalesSummaryDto>))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetTodaysSales([FromRoute] Guid tenantId)
    {
        if (!await IsAuthorizedForRestaurant(tenantId))
        {
            return Forbid();
        }

        var result = await _dashboardService.GetTodaysSalesAsync(tenantId);
        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // GET /api/dashboard/{tenantId}/sales
    // -----------------------------------------------------------------------

    /// <summary>
    /// Returns an aggregated sales report for the restaurant over a custom date range.
    /// Revenue is calculated from Completed orders only.
    /// </summary>
    /// <param name="tenantId">The restaurant identifier.</param>
    /// <param name="fromDate">The inclusive start date (YYYY-MM-DD).</param>
    /// <param name="toDate">The inclusive end date (YYYY-MM-DD).</param>
    [HttpGet("{tenantId:guid}/sales")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<SalesSummaryDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetSalesReport(
        [FromRoute] Guid tenantId,
        [FromQuery] DateTime fromDate = default,
        [FromQuery] DateTime toDate = default)
    {
        if (!await IsAuthorizedForRestaurant(tenantId))
        {
            return Forbid();
        }

        // Default to last 30 days if not specified
        if (fromDate == default) fromDate = DateTime.UtcNow.AddDays(-30);
        if (toDate == default) toDate = DateTime.UtcNow;

        // A client-supplied ?fromDate=2026-08-01 model-binds as Kind=Unspecified, which Npgsql
        // rejects outright against a timestamptz column ("only UTC is supported") - the defaulted
        // branch above is already Utc and unaffected, but this normalizes both paths the same way
        // rather than leaving a client-supplied date to crash the request with a 500.
        fromDate = DateTime.SpecifyKind(fromDate, DateTimeKind.Utc);
        toDate = DateTime.SpecifyKind(toDate, DateTimeKind.Utc);

        var result = await _dashboardService.GetSalesReportAsync(tenantId, fromDate, toDate);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // PUT /api/dashboard/{tenantId}/availability
    // -----------------------------------------------------------------------

    /// <summary>
    /// Updates the open/closed availability state of the restaurant.
    /// When IsOpen is false, new customer checkout orders will be rejected with the ClosedMessage.
    /// </summary>
    /// <param name="tenantId">The restaurant identifier.</param>
    /// <param name="request">The availability update request body.</param>
    /// <example>
    /// Request body:
    /// {
    ///   "isOpen": false,
    ///   "closedMessage": "Closed for maintenance until 6PM"
    /// }
    /// </example>
    [HttpPut("{tenantId:guid}/availability")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<DashboardSummaryDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> UpdateAvailability(
        [FromRoute] Guid tenantId,
        [FromBody] UpdateAvailabilityRequest request)
    {
        if (!await IsAuthorizedForRestaurant(tenantId))
        {
            return Forbid();
        }

        var result = await _dashboardService.UpdateAvailabilityAsync(
            tenantId, request.IsOpen, request.ClosedMessage);

        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // PUT /api/dashboard/{tenantId}/orders/{orderId}/status
    // -----------------------------------------------------------------------

    /// <summary>
    /// Updates the status of an order using the existing OrderService state machine.
    /// Valid transitions: New→Accepted, Accepted→Preparing, Preparing→ReadyForPickup,
    /// ReadyForPickup→Completed; Cancellation allowed from New and Accepted.
    /// </summary>
    /// <param name="tenantId">The restaurant identifier.</param>
    /// <param name="orderId">The order identifier.</param>
    /// <param name="request">The status update request.</param>
    [HttpPut("{tenantId:guid}/orders/{orderId:guid}/status")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<OrderDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> UpdateOrderStatus(
        [FromRoute] Guid tenantId,
        [FromRoute] Guid orderId,
        [FromBody] UpdateOrderStatusRequest request)
    {
        if (!await IsAuthorizedForRestaurant(tenantId))
        {
            return Forbid();
        }

        // Verify order belongs to this restaurant
        var orderCheck = await _dashboardService.GetOrderDetailAsync(tenantId, orderId);
        if (!orderCheck.Success)
        {
            return orderCheck.Message == "Access denied."
                ? Forbid()
                : NotFound(orderCheck);
        }

        // Delegate to existing OrderService (preserves the state machine)
        var result = await _orderService.UpdateOrderStatusAsync(orderId, request.Status);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // Private Helpers
    // -----------------------------------------------------------------------

    /// <summary>
    /// Verifies the calling user is either an Admin or the owner of the specified restaurant.
    /// </summary>
    private async Task<bool> IsAuthorizedForRestaurant(Guid tenantId)
    {
        // Admin role bypasses ownership checks
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)
                       ?? User.FindFirst("sub");

        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            _logger.LogWarning("Unauthorized Dashboard Access Attempt: missing or invalid user identity claim.");
            return false;
        }

        var memberships = await _unitOfWork.TenantMemberships.FindAsync(m =>
            m.UserId == userId &&
            m.TenantId == tenantId &&
            m.Status == "Active" &&
            !m.IsDeleted);

        if (!memberships.Any())
        {
            _logger.LogWarning(
                "Unauthorized Dashboard Access Attempt: UserId={UserId} attempted to access TenantId={TenantId}",
                userId, tenantId);
            return false;
        }

        return true;
    }
}
