using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Interfaces;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Order;
using RestaurantBotPOC.Platform.Core.Interfaces;

using Modules.Restaurant.Api.Filters;

namespace Modules.Restaurant.Api.Controllers;

/// <summary>
/// Handles restaurant owner-facing order management, pending queue monitoring, and order status lifecycle updates.
/// </summary>
[ApiController]
[Route("api/orders")]
[AuthorizeTenant(Roles = "RestaurantOwner")]
public class OrderManagementController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IDashboardService _dashboardService;
    private readonly ICustomerIssueService _issueService;
    private readonly IValidator<UpdateOrderStatusRequest> _statusValidator;
    private readonly ITenantContext _tenantContext;

    public OrderManagementController(
        IOrderService orderService,
        IDashboardService dashboardService,
        ICustomerIssueService issueService,
        IValidator<UpdateOrderStatusRequest> statusValidator,
        ITenantContext tenantContext)
    {
        _orderService = orderService;
        _dashboardService = dashboardService;
        _issueService = issueService;
        _statusValidator = statusValidator;
        _tenantContext = tenantContext;
    }

    /// <summary>
    /// Retrieves all pending orders (New status) for a specific restaurant.
    /// </summary>
    [HttpGet("pending")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<OrderDto>>))]
    public async Task<IActionResult> GetPending([FromQuery] Guid tenantId)
    {
        var result = await _orderService.GetPendingOrdersAsync(tenantId);
        return Ok(result);
    }

    /// <summary>
    /// Retrieves complete order details for management review. Uses IDashboardService, not
    /// IOrderService.GetOrderByIdAsync - that method enforces the order's own CUSTOMER being
    /// phone/OTP-verified (a customer-self-service IDOR guard), which has nothing to do with this
    /// endpoint's caller: a RestaurantOwner already authorized for this order's tenant by
    /// AuthorizeTenantAttribute above. Applying the customer check here made this endpoint 404
    /// for essentially every real order, since OTP verification is a live, ephemeral session
    /// state - not something a past order's customer stays "verified" for indefinitely.
    /// </summary>
    [HttpGet("manage/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<OrderDto>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetManagementDetails([FromRoute] Guid id)
    {
        // AuthorizeTenantAttribute has already resolved and set the owning tenant for this order
        // id before this action runs (see its "OrderManagement" route-id branch), so TenantId is
        // guaranteed set here for any caller that passed authorization.
        var result = await _dashboardService.GetOrderDetailAsync(_tenantContext.TenantId!.Value, id);
        if (!result.Success)
        {
            return result.Message == "Access denied."
                ? Forbid()
                : NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Updates the status of an order, enforcing state transition validity rules.
    /// </summary>
    [HttpPut("{id:guid}/status")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<OrderDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> UpdateStatus([FromRoute] Guid id, [FromBody] UpdateOrderStatusRequest request)
    {
        var validationResult = await _statusValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var result = await _orderService.UpdateOrderStatusAsync(id, request.Status);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Retrieves all reported customer issues for the specified restaurant.
    /// </summary>
    [HttpGet("issues")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<CustomerIssueDto>>))]
    public async Task<IActionResult> GetIssues([FromQuery] Guid tenantId)
    {
        var result = await _issueService.GetIssuesForTenantAsync(tenantId);
        return Ok(result);
    }

    /// <summary>
    /// Marks a reported customer issue as resolved.
    /// </summary>
    [HttpPut("issues/{issueId:guid}/resolve")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> ResolveIssue([FromRoute] Guid issueId, [FromQuery] Guid tenantId)
    {
        var result = await _issueService.ResolveIssueAsync(issueId, tenantId);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }
}
