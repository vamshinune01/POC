namespace RestaurantBotPOC.Contracts.DTOs.Billing;

public class GenerateInvoiceRequest
{
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
}
