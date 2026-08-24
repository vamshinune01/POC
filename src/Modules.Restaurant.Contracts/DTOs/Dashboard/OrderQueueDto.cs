namespace Modules.Restaurant.Contracts.DTOs.Dashboard;

/// <summary>
/// Lightweight order item for the restaurant order queue display.
/// </summary>
public class OrderQueueDto
{
    /// <summary>Gets or sets the order identifier.</summary>
    public Guid OrderId { get; set; }

    /// <summary>Gets or sets the human-readable order number (e.g. ORD-20260712-0001).</summary>
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>Gets or sets the full name of the customer who placed the order.</summary>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Gets or sets the customer's phone number.</summary>
    public string CustomerPhone { get; set; } = string.Empty;

    /// <summary>Gets or sets the total charged amount including tax and add-ons.</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Gets or sets the current status string of the order.</summary>
    public string OrderStatus { get; set; } = string.Empty;

    /// <summary>Gets or sets the date and time the order was placed.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Gets or sets the requested pickup time. Null if not specified.</summary>
    public DateTime? PickupTime { get; set; }

    /// <summary>Gets or sets the number of distinct items in the order.</summary>
    public int ItemCount { get; set; }
}
