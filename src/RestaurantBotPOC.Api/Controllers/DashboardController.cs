using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Dashboard;
using RestaurantBotPOC.Contracts.DTOs.Order;
using RestaurantBotPOC.Domain.Interfaces;

namespace RestaurantBotPOC.Api.Controllers;

/// <summary>
/// Restaurant Operations Dashboard API.
/// Provides restaurant owners and staff with real-time operational summaries,
/// filtered order queues, sales reports, and availability management.
/// All endpoints require authentication and RestaurantOwner or Admin role.
/// Ownership is enforced — an owner can only access their own restaurant's data.
/// </summary>
[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "Admin,RestaurantOwner")]
[Produces("application/json")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IOrderService _orderService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        IDashboardService dashboardService,
        IOrderService orderService,
        IUnitOfWork unitOfWork,
        ILogger<DashboardController> logger)
    {
        _dashboardService = dashboardService;
        _orderService = orderService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // -----------------------------------------------------------------------
    // GET /api/dashboard/{restaurantId}/summary
    // -----------------------------------------------------------------------

    /// <summary>
    /// Returns the current operational summary for a restaurant including order counts
    /// by status, total sales today, and restaurant availability state.
    /// </summary>
    /// <param name="restaurantId">The restaurant identifier.</param>
    [HttpGet("{restaurantId:guid}/summary")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<DashboardSummaryDto>))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetSummary([FromRoute] Guid restaurantId)
    {
        if (!await IsAuthorizedForRestaurant(restaurantId))
        {
            return Forbid();
        }

        var result = await _dashboardService.GetSummaryAsync(restaurantId);
        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // GET /api/dashboard/{restaurantId}/orders
    // -----------------------------------------------------------------------

    /// <summary>
    /// Returns a paginated, optionally status-filtered list of orders in the restaurant queue.
    /// Useful for the order management board.
    /// </summary>
    /// <param name="restaurantId">The restaurant identifier.</param>
    /// <param name="status">Optional status filter (New, Accepted, Preparing, ReadyForPickup, Completed, Cancelled).</param>
    /// <param name="pageNumber">Page number (default 1).</param>
    /// <param name="pageSize">Page size (default 20, max 100).</param>
    [HttpGet("{restaurantId:guid}/orders")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PagedResponse<OrderQueueDto>))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetOrders(
        [FromRoute] Guid restaurantId,
        [FromQuery] string? status = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        if (!await IsAuthorizedForRestaurant(restaurantId))
        {
            return Forbid();
        }

        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var result = await _dashboardService.GetOrderQueueAsync(restaurantId, status, pageNumber, pageSize);
        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // GET /api/dashboard/{restaurantId}/orders/{orderId}
    // -----------------------------------------------------------------------

    /// <summary>
    /// Returns complete order details including customer info, all items with customizations,
    /// add-ons, spice levels, payment record, and current status.
    /// </summary>
    /// <param name="restaurantId">The restaurant identifier.</param>
    /// <param name="orderId">The order identifier.</param>
    [HttpGet("{restaurantId:guid}/orders/{orderId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<OrderDto>))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetOrderDetail(
        [FromRoute] Guid restaurantId,
        [FromRoute] Guid orderId)
    {
        if (!await IsAuthorizedForRestaurant(restaurantId))
        {
            return Forbid();
        }

        var result = await _dashboardService.GetOrderDetailAsync(restaurantId, orderId);
        if (!result.Success)
        {
            return result.Message == "Access denied."
                ? Forbid()
                : NotFound(result);
        }

        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // GET /api/dashboard/{restaurantId}/sales/today
    // -----------------------------------------------------------------------

    /// <summary>
    /// Returns today's aggregated sales summary for the restaurant.
    /// Revenue is calculated from Completed orders only.
    /// </summary>
    /// <param name="restaurantId">The restaurant identifier.</param>
    [HttpGet("{restaurantId:guid}/sales/today")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<SalesSummaryDto>))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetTodaysSales([FromRoute] Guid restaurantId)
    {
        if (!await IsAuthorizedForRestaurant(restaurantId))
        {
            return Forbid();
        }

        var result = await _dashboardService.GetTodaysSalesAsync(restaurantId);
        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // GET /api/dashboard/{restaurantId}/sales
    // -----------------------------------------------------------------------

    /// <summary>
    /// Returns an aggregated sales report for the restaurant over a custom date range.
    /// Revenue is calculated from Completed orders only.
    /// </summary>
    /// <param name="restaurantId">The restaurant identifier.</param>
    /// <param name="fromDate">The inclusive start date (YYYY-MM-DD).</param>
    /// <param name="toDate">The inclusive end date (YYYY-MM-DD).</param>
    [HttpGet("{restaurantId:guid}/sales")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<SalesSummaryDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetSalesReport(
        [FromRoute] Guid restaurantId,
        [FromQuery] DateTime fromDate = default,
        [FromQuery] DateTime toDate = default)
    {
        if (!await IsAuthorizedForRestaurant(restaurantId))
        {
            return Forbid();
        }

        // Default to last 30 days if not specified
        if (fromDate == default) fromDate = DateTime.UtcNow.AddDays(-30);
        if (toDate == default) toDate = DateTime.UtcNow;

        var result = await _dashboardService.GetSalesReportAsync(restaurantId, fromDate, toDate);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // PUT /api/dashboard/{restaurantId}/availability
    // -----------------------------------------------------------------------

    /// <summary>
    /// Updates the open/closed availability state of the restaurant.
    /// When IsOpen is false, new customer checkout orders will be rejected with the ClosedMessage.
    /// </summary>
    /// <param name="restaurantId">The restaurant identifier.</param>
    /// <param name="request">The availability update request body.</param>
    /// <example>
    /// Request body:
    /// {
    ///   "isOpen": false,
    ///   "closedMessage": "Closed for maintenance until 6PM"
    /// }
    /// </example>
    [HttpPut("{restaurantId:guid}/availability")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<DashboardSummaryDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> UpdateAvailability(
        [FromRoute] Guid restaurantId,
        [FromBody] UpdateAvailabilityRequest request)
    {
        if (!await IsAuthorizedForRestaurant(restaurantId))
        {
            return Forbid();
        }

        var result = await _dashboardService.UpdateAvailabilityAsync(
            restaurantId, request.IsOpen, request.ClosedMessage);

        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    // -----------------------------------------------------------------------
    // PUT /api/dashboard/{restaurantId}/orders/{orderId}/status
    // -----------------------------------------------------------------------

    /// <summary>
    /// Updates the status of an order using the existing OrderService state machine.
    /// Valid transitions: New→Accepted, Accepted→Preparing, Preparing→ReadyForPickup,
    /// ReadyForPickup→Completed; Cancellation allowed from New and Accepted.
    /// </summary>
    /// <param name="restaurantId">The restaurant identifier.</param>
    /// <param name="orderId">The order identifier.</param>
    /// <param name="request">The status update request.</param>
    [HttpPut("{restaurantId:guid}/orders/{orderId:guid}/status")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<OrderDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> UpdateOrderStatus(
        [FromRoute] Guid restaurantId,
        [FromRoute] Guid orderId,
        [FromBody] UpdateOrderStatusRequest request)
    {
        if (!await IsAuthorizedForRestaurant(restaurantId))
        {
            return Forbid();
        }

        // Verify order belongs to this restaurant
        var orderCheck = await _dashboardService.GetOrderDetailAsync(restaurantId, orderId);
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
    private async Task<bool> IsAuthorizedForRestaurant(Guid restaurantId)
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

        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user == null || user.RestaurantId != restaurantId)
        {
            _logger.LogWarning(
                "Unauthorized Dashboard Access Attempt: UserId={UserId} attempted to access RestaurantId={RestaurantId}",
                userId, restaurantId);
            return false;
        }

        return true;
    }
}
