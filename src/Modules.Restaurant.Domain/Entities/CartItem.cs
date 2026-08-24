using RestaurantBotPOC.Platform.Core.Common;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents an item within a shopping cart.
/// </summary>
public class CartItem : AuditableEntity
{
    public CartItem()
    {
        Id = Guid.Empty; // Overrides BaseEntity Guid.NewGuid() to let EF Core detect it as a new record
    }

    /// <summary>
    /// Gets or sets the associated cart identifier.
    /// </summary>
    public Guid CartId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the associated cart.
    /// </summary>
    public Cart Cart { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated menu item identifier.
    /// </summary>
    public Guid MenuItemId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the menu item.
    /// </summary>
    public MenuItem MenuItem { get; set; } = null!;

    /// <summary>
    /// Gets or sets the quantity of this item.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Gets or sets the unit price of the item at the time it was added.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Gets or sets the chosen spice level identifier. Optional.
    /// </summary>
    public Guid? SpiceLevelId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the chosen spice level.
    /// </summary>
    public SpiceLevel? SpiceLevel { get; set; }

    /// <summary>
    /// Gets or sets the special instructions.
    /// </summary>
    public string? SpecialInstructions { get; set; }

    /// <summary>
    /// Gets or sets the collection of add-ons selected for this cart item.
    /// </summary>
    public ICollection<CartItemAddOn> CartItemAddOns { get; set; } = new List<CartItemAddOn>();
}
