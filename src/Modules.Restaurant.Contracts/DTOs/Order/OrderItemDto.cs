namespace Modules.Restaurant.Contracts.DTOs.Order;

/// <summary>
/// Data Transfer Object representing a static snapshot of a menu item in an order.
/// </summary>
public class OrderItemDto
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid MenuItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string? SpiceLevelName { get; set; }
    public string? SpecialInstructions { get; set; }
    public DateTime CreatedDate { get; set; }
    public List<OrderItemAddOnDto> OrderItemAddOns { get; set; } = new();
}
