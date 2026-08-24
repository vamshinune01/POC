namespace Modules.Restaurant.Contracts.DTOs.Bot;

/// <summary>
/// Status and reference information for order updates.
/// </summary>
public class BotOrderResponse
{
    public string OrderNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string Message { get; set; } = string.Empty;
}
