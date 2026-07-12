using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Bot;

namespace RestaurantBotPOC.Application.Interfaces;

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
    Task<ApiResponse<BotMenuResponse>> GetBotMenuAsync(Guid restaurantId);

    /// <summary>
    /// Searches menu items by keyword query for AI entity resolution.
    /// </summary>
    Task<ApiResponse<IReadOnlyList<MenuSearchResponse>>> SearchMenuAsync(Guid restaurantId, string query);

    /// <summary>
    /// Resolves natural language spice level and add-on names to their database identifiers and adds to cart.
    /// </summary>
    Task<ApiResponse<BotCartResponse>> AddToCartAsync(BotAddToCartRequest request);

    /// <summary>
    /// Returns the simplified cart details for the specified customer.
    /// </summary>
    Task<ApiResponse<BotCartResponse>> GetCartAsync(Guid customerId);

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
    Task<ApiResponse<BotOrderResponse>> GetOrderStatusAsync(string orderNumber);
}
