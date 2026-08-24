namespace Modules.Restaurant.Contracts.DTOs.Order;

/// <summary>
/// Data Transfer Object representing a payment transaction log.
/// </summary>
public class PaymentDto
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime PaymentDate { get; set; }
    public DateTime CreatedDate { get; set; }
}
