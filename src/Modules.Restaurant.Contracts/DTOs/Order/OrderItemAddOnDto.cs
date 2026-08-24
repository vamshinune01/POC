namespace Modules.Restaurant.Contracts.DTOs.Order;

/// <summary>
/// Data Transfer Object representing a static snapshot of an order item add-on customization.
/// </summary>
public class OrderItemAddOnDto
{
    public Guid Id { get; set; }
    public Guid OrderItemId { get; set; }
    public string AddOnName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public DateTime CreatedDate { get; set; }
}
