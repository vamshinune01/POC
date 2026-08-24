using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Interfaces;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Order;

namespace Modules.Restaurant.Api.Controllers;

/// <summary>
/// Handles customer-facing order operations including checkout, order retrieval, and order history.
/// </summary>
[ApiController]
[Route("api/orders")]
public class OrderController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ICustomerIssueService _issueService;
    private readonly IValidator<CheckoutRequest> _checkoutValidator;
    private readonly IValidator<ReportIssueRequest> _issueValidator;

    public OrderController(
        IOrderService orderService,
        ICustomerIssueService issueService,
        IValidator<CheckoutRequest> checkoutValidator,
        IValidator<ReportIssueRequest> issueValidator)
    {
        _orderService = orderService;
        _issueService = issueService;
        _checkoutValidator = checkoutValidator;
        _issueValidator = issueValidator;
    }

    /// <summary>
    /// Submits a new pickup order from the customer's active shopping cart.
    /// </summary>
    [HttpPost("checkout")]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ApiResponse<OrderResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request)
    {
        var validationResult = await _checkoutValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var result = await _orderService.CheckoutAsync(request);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Retrieves the details of a specific order.
    /// </summary>
    [HttpGet("{orderId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<OrderDto>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetById([FromRoute] Guid orderId)
    {
        var result = await _orderService.GetOrderByIdAsync(orderId);
        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Retrieves the list of all orders placed by a specific customer.
    /// </summary>
    [HttpGet("/api/customer/{restaurantCustomerId:guid}/orders")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<OrderDto>>))]
    public async Task<IActionResult> GetCustomerOrders([FromRoute] Guid restaurantCustomerId)
    {
        var result = await _orderService.GetCustomerOrdersAsync(restaurantCustomerId);
        return Ok(result);
    }

    /// <summary>
    /// Reports a customer issue or complaint for a specific order.
    /// </summary>
    [HttpPost("issues")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> ReportIssue([FromBody] ReportIssueRequest request)
    {
        var validationResult = await _issueValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var result = await _issueService.ReportIssueAsync(request.OrderId, request.PhoneNumber, request.Description);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }
}
