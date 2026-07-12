namespace RestaurantBotPOC.Contracts.DTOs.Dashboard;

/// <summary>
/// Aggregated operational dashboard summary for a restaurant for today.
/// </summary>
public class DashboardSummaryDto
{
    /// <summary>Gets or sets the restaurant identifier.</summary>
    public Guid RestaurantId { get; set; }

    /// <summary>Gets or sets the restaurant name.</summary>
    public string RestaurantName { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the restaurant is currently open.</summary>
    public bool IsOpen { get; set; }

    /// <summary>Gets or sets the message shown when the restaurant is closed.</summary>
    public string? ClosedMessage { get; set; }

    /// <summary>Gets or sets the total number of orders placed today.</summary>
    public int TotalOrdersToday { get; set; }

    /// <summary>Gets or sets the number of orders with status New.</summary>
    public int NewOrdersCount { get; set; }

    /// <summary>Gets or sets the number of orders with status Accepted.</summary>
    public int AcceptedOrdersCount { get; set; }

    /// <summary>Gets or sets the number of orders with status Preparing.</summary>
    public int PreparingOrdersCount { get; set; }

    /// <summary>Gets or sets the number of orders with status ReadyForPickup.</summary>
    public int ReadyForPickupCount { get; set; }

    /// <summary>Gets or sets the number of orders with status Completed.</summary>
    public int CompletedOrdersCount { get; set; }

    /// <summary>Gets or sets the number of orders with status Cancelled.</summary>
    public int CancelledOrdersCount { get; set; }

    /// <summary>Gets or sets the total revenue from completed orders today.</summary>
    public decimal TotalSalesToday { get; set; }

    /// <summary>Gets or sets the average order value from completed orders today.</summary>
    public decimal AverageOrderValue { get; set; }
}
