namespace RestaurantBotPOC.Contracts.DTOs.Order;

/// <summary>
/// Model containing parameters required to place an order from the customer's shopping cart.
/// </summary>
public class CheckoutRequest
{
    /// <summary>
    /// Gets or sets the customer identifier. Required.
    /// </summary>
    public Guid RestaurantCustomerId { get; set; }

    /// <summary>
    /// Gets or sets the payment method chosen (e.g., Card, Cash, Online). Required.
    /// </summary>
    public string PaymentMethod { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the requested pickup date and time. Optional.
    /// </summary>
    public DateTime? PickupTime { get; set; }

    /// <summary>
    /// Gets or sets custom notes for the kitchen. Optional.
    /// </summary>
    public string? CustomerNotes { get; set; }
}
