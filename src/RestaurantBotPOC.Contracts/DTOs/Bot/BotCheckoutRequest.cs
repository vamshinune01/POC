namespace RestaurantBotPOC.Contracts.DTOs.Bot;

/// <summary>
/// Payload to place order from chatbot or voice channel.
/// </summary>
public class BotCheckoutRequest
{
    /// <summary>
    /// Gets or sets the customer identifier.
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Gets or sets the chosen payment method (e.g. Card, Cash, Online).
    /// </summary>
    public string PaymentMethod { get; set; } = string.Empty;
}
