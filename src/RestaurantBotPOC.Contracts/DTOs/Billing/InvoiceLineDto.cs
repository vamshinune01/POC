namespace RestaurantBotPOC.Contracts.DTOs.Billing;

public class InvoiceLineDto
{
    public string MetricType { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
}
