using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Cart;

namespace Modules.Restaurant.Application.Interfaces;

/// <summary>
/// Service contract for Cart management operations.
/// </summary>
public interface ICartService
{
    /// <summary>
    /// Adds an item to a customer's cart, creating the cart first if it does not exist.
    /// </summary>
    Task<ApiResponse<CartDto>> AddToCartAsync(AddToCartRequest request);

    /// <summary>
    /// Retrieves a customer's cart summary.
    /// </summary>
    Task<ApiResponse<CartDto>> GetByCustomerIdAsync(Guid restaurantCustomerId);

    /// <summary>
    /// Updates an existing cart item's details (quantity, instructions, customizations).
    /// </summary>
    Task<ApiResponse<CartDto>> UpdateCartItemAsync(Guid cartItemId, UpdateCartItemRequest request);

    /// <summary>
    /// Removes an item from the cart.
    /// </summary>
    Task<ApiResponse<bool>> RemoveCartItemAsync(Guid cartItemId);

    /// <summary>
    /// Clears all items in the customer's cart.
    /// </summary>
    Task<ApiResponse<bool>> ClearCartAsync(Guid restaurantCustomerId);
}
