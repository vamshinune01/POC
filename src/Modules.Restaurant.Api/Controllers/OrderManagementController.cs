using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Interfaces;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Order;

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
    private readonly ICustomerIssueService _issueService;
    private readonly IValidator<UpdateOrderStatusRequest> _statusValidator;

    public OrderManagementController(
        IOrderService orderService,
        ICustomerIssueService issueService,
        IValidator<UpdateOrderStatusRequest> statusValidator)
    {
        _orderService = orderService;
        _issueService = issueService;
        _statusValidator = statusValidator;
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
    /// Retrieves complete order details for management review.
    /// </summary>
    [HttpGet("manage/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<OrderDto>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetManagementDetails([FromRoute] Guid id)
    {
        var result = await _orderService.GetOrderByIdAsync(id);
        if (!result.Success)
        {
            return NotFound(result);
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
