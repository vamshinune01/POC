namespace Modules.Restaurant.Contracts.DTOs.Dashboard;

/// <summary>
/// Aggregated sales report for a specific date or date range.
/// </summary>
public class SalesSummaryDto
{
    /// <summary>Gets or sets the start date of the report period.</summary>
    public DateTime FromDate { get; set; }

    /// <summary>Gets or sets the end date of the report period.</summary>
    public DateTime ToDate { get; set; }

    /// <summary>Gets or sets the total number of orders in the period (all statuses).</summary>
    public int TotalOrders { get; set; }

    /// <summary>Gets or sets the total revenue from Completed orders only.</summary>
    public decimal TotalRevenue { get; set; }

    /// <summary>Gets or sets the average order value from Completed orders.</summary>
    public decimal AverageOrderValue { get; set; }

    /// <summary>Gets or sets the number of successfully Completed orders.</summary>
    public int CompletedOrders { get; set; }

    /// <summary>Gets or sets the number of Cancelled orders.</summary>
    public int CancelledOrders { get; set; }
}
