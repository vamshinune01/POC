using RestaurantBotPOC.Platform.Core.Common;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents a static snapshot of selected add-on customization for an order item.
/// </summary>
public class OrderItemAddOn : BaseEntity
{
    public OrderItemAddOn()
    {
        Id = Guid.Empty; // Overrides BaseEntity Guid.NewGuid() to let EF Core detect it as a new record
        CreatedDate = DateTime.UtcNow;
    }

    /// <summary>
    /// Gets or sets the associated order item identifier.
    /// </summary>
    public Guid OrderItemId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the order item.
    /// </summary>
    public OrderItem OrderItem { get; set; } = null!;

    /// <summary>
    /// Gets or sets the snapshot name of the add-on.
    /// </summary>
    public string AddOnName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the price of the add-on at placement time.
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Gets or sets the creation date.
    /// </summary>
    public DateTime CreatedDate { get; set; }
}
