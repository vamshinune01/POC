using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Bot;

namespace Modules.Restaurant.Application.Interfaces;

/// <summary>
/// Service interface for AI Bot ordering integration, serving simplified payload structures and session flows.
/// </summary>
public interface IBotOrderingService
{
    /// <summary>
    /// Starts a bot session for a customer, creating a profile if the phone is not yet registered.
    /// </summary>
    Task<ApiResponse<BotSessionResponse>> StartSessionAsync(BotSessionRequest request);

    /// <summary>
    /// Returns the complete restaurant menu optimized and formatted for AI platforms.
    /// </summary>
    Task<ApiResponse<BotMenuResponse>> GetBotMenuAsync(Guid tenantId);

    /// <summary>
    /// Searches menu items by keyword query for AI entity resolution.
    /// </summary>
    Task<ApiResponse<IReadOnlyList<MenuSearchResponse>>> SearchMenuAsync(Guid tenantId, string query);

    /// <summary>
    /// Resolves natural language spice level and add-on names to their database identifiers and adds to cart.
    /// </summary>
    Task<ApiResponse<BotCartResponse>> AddToCartAsync(BotAddToCartRequest request);

    /// <summary>
    /// Returns the simplified cart details for the specified customer.
    /// </summary>
    Task<ApiResponse<BotCartResponse>> GetCartAsync(Guid restaurantCustomerId);

    /// <summary>
    /// Removes a specified item from the customer's cart.
    /// </summary>
    Task<ApiResponse<bool>> RemoveCartItemAsync(Guid cartItemId);

    /// <summary>
    /// Finalizes cart checkout and creates the order record.
    /// </summary>
    Task<ApiResponse<BotOrderResponse>> PlaceOrderAsync(BotCheckoutRequest request);

    /// <summary>
    /// Retrieves current progress status for an order by its reference number.
    /// </summary>
    Task<ApiResponse<BotOrderResponse>> GetOrderStatusAsync(string orderNumber, string? phoneNumber = null);

    /// <summary>
    /// Retrieves full detailed info about a restaurant for bot consumption (Dialogue 9 FAQ).
    /// </summary>
    Task<ApiResponse<BotTenantResponse>> GetRestaurantDetailsAsync(Guid tenantId);

    /// <summary>
    /// Updates quantity of an item in the cart.
    /// </summary>
    Task<ApiResponse<BotCartResponse>> UpdateCartItemQuantityAsync(Guid cartItemId, int newQuantity);

    /// <summary>
    /// Clears the customer's shopping cart.
    /// </summary>
    Task<ApiResponse<bool>> ClearCartAsync(Guid restaurantCustomerId);
}
