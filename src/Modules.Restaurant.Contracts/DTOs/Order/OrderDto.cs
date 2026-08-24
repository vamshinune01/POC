namespace Modules.Restaurant.Contracts.DTOs.Order;

/// <summary>
/// Data Transfer Object representing a customer order and all related details.
/// </summary>
public class OrderDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid TenantId { get; set; }
    public Guid RestaurantCustomerId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal AddOnsTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public DateTime? PickupTime { get; set; }
    public string? CustomerNotes { get; set; }
    public DateTime CreatedDate { get; set; }
    public List<OrderItemDto> OrderItems { get; set; } = new();
    public PaymentDto? Payment { get; set; }
}
