namespace Modules.Restaurant.Contracts.DTOs.Order;

/// <summary>
/// Model containing response parameters for a successful order placement.
/// </summary>
public class OrderResponse
{
    /// <summary>
    /// Gets or sets the created order identifier.
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Gets or sets the readable order number generated (e.g. ORD-YYYYMMDD-0001).
    /// </summary>
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the total transaction amount.
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Gets or sets the status of the order.
    /// </summary>
    public string OrderStatus { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the status of the payment.
    /// </summary>
    public string PaymentStatus { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the generated external transaction identifier.
    /// </summary>
    public string TransactionId { get; set; } = string.Empty;
}
