using RestaurantBotPOC.Platform.Core.Common;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents a menu item snapshot recorded inside a finalized customer order.
/// </summary>
public class OrderItem : BaseEntity
{
    public OrderItem()
    {
        Id = Guid.Empty; // Overrides BaseEntity Guid.NewGuid() to let EF Core detect it as a new record
        CreatedDate = DateTime.UtcNow;
    }

    /// <summary>
    /// Gets or sets the associated order identifier.
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the order.
    /// </summary>
    public Order Order { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated menu item identifier.
    /// </summary>
    public Guid MenuItemId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the menu item.
    /// </summary>
    public MenuItem MenuItem { get; set; } = null!;

    /// <summary>
    /// Gets or sets the snapshot name of the menu item.
    /// </summary>
    public string ItemName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the quantity ordered.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Gets or sets the unit price snapshot of the item.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Gets or sets the snapshot name of the chosen spice level. Optional.
    /// </summary>
    public string? SpiceLevelName { get; set; }

    /// <summary>
    /// Gets or sets the special instructions. Optional.
    /// </summary>
    public string? SpecialInstructions { get; set; }

    /// <summary>
    /// Gets or sets the date and time when this order item was created.
    /// </summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>
    /// Gets or sets the collection of add-ons selected for this order item.
    /// </summary>
    public ICollection<OrderItemAddOn> OrderItemAddOns { get; set; } = new List<OrderItemAddOn>();
}
