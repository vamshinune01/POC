namespace Modules.Restaurant.Contracts.DTOs.Cart;

/// <summary>
/// Request payload to add an item to a customer's shopping cart.
/// </summary>
public class AddToCartRequest
{
    /// <summary>
    /// Gets or sets the customer identifier.
    /// </summary>
    public Guid RestaurantCustomerId { get; set; }

    /// <summary>
    /// Gets or sets the menu item identifier.
    /// </summary>
    public Guid MenuItemId { get; set; }

    /// <summary>
    /// Gets or sets the quantity to add.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Gets or sets the chosen spice level identifier. Optional.
    /// </summary>
    public Guid? SpiceLevelId { get; set; }

    /// <summary>
    /// Gets or sets the list of selected add-on identifiers. Optional.
    /// </summary>
    public List<Guid> AddOnIds { get; set; } = new();

    /// <summary>
    /// Gets or sets any special instructions. Optional.
    /// </summary>
    public string? SpecialInstructions { get; set; }
}
