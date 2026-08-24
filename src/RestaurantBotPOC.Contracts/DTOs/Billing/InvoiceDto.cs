namespace RestaurantBotPOC.Contracts.DTOs.Billing;

public class InvoiceDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid BillingPeriodId { get; set; }
    public Guid PricingPlanId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime IssuedDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public List<InvoiceLineDto> Lines { get; set; } = new();
}
