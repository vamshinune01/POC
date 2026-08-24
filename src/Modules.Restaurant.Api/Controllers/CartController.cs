using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Interfaces;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Cart;

namespace Modules.Restaurant.Api.Controllers;

/// <summary>
/// Handles customer shopping cart management.
/// </summary>
[ApiController]
[Route("api/cart")]
[AllowAnonymous]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;
    private readonly IValidator<AddToCartRequest> _addToCartValidator;
    private readonly IValidator<UpdateCartItemRequest> _updateCartItemValidator;

    public CartController(
        ICartService cartService,
        IValidator<AddToCartRequest> addToCartValidator,
        IValidator<UpdateCartItemRequest> updateCartItemValidator)
    {
        _cartService = cartService;
        _addToCartValidator = addToCartValidator;
        _updateCartItemValidator = updateCartItemValidator;
    }

    /// <summary>
    /// Adds an item with chosen options to the customer's cart.
    /// </summary>
    [HttpPost("items")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<CartDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
    {
        var validationResult = await _addToCartValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var response = await _cartService.AddToCartAsync(request);
        if (!response.Success)
        {
            return BadRequest(response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Retrieves the cart summary for a specific customer.
    /// </summary>
    [HttpGet("{restaurantCustomerId}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<CartDto>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetCart([FromRoute] Guid restaurantCustomerId)
    {
        var response = await _cartService.GetByCustomerIdAsync(restaurantCustomerId);
        if (!response.Success)
        {
            return NotFound(response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Updates quantity or options for an item in the cart.
    /// </summary>
    [HttpPut("items/{cartItemId}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<CartDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> UpdateCartItem([FromRoute] Guid cartItemId, [FromBody] UpdateCartItemRequest request)
    {
        var validationResult = await _updateCartItemValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var response = await _cartService.UpdateCartItemAsync(cartItemId, request);
        if (!response.Success)
        {
            return BadRequest(response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Removes a single item from the cart.
    /// </summary>
    [HttpDelete("items/{cartItemId}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<bool>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> RemoveCartItem([FromRoute] Guid cartItemId)
    {
        var response = await _cartService.RemoveCartItemAsync(cartItemId);
        if (!response.Success)
        {
            return BadRequest(response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Clears the entire cart for a customer.
    /// </summary>
    [HttpDelete("{restaurantCustomerId}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<bool>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> ClearCart([FromRoute] Guid restaurantCustomerId)
    {
        var response = await _cartService.ClearCartAsync(restaurantCustomerId);
        if (!response.Success)
        {
            return BadRequest(response);
        }

        return Ok(response);
    }
}
