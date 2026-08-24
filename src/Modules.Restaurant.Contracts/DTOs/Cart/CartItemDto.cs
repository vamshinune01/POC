namespace Modules.Restaurant.Contracts.DTOs.Cart;

/// <summary>
/// Data transfer object representing a cart item details.
/// </summary>
public class CartItemDto
{
    /// <summary>
    /// Gets or sets the unique identifier of the cart item.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the associated menu item identifier.
    /// </summary>
    public Guid MenuItemId { get; set; }

    /// <summary>
    /// Gets or sets the menu item's name.
    /// </summary>
    public string MenuItemName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the quantity of this item.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Gets or sets the unit price of the item itself.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Gets or sets the selected spice level identifier. Optional.
    /// </summary>
    public Guid? SpiceLevelId { get; set; }

    /// <summary>
    /// Gets or sets the selected spice level name. Optional.
    /// </summary>
    public string? SpiceLevelName { get; set; }

    /// <summary>
    /// Gets or sets the special instructions. Optional.
    /// </summary>
    public string? SpecialInstructions { get; set; }

    /// <summary>
    /// Gets or sets the list of selected add-ons.
    /// </summary>
    public List<CartItemAddOnDto> AddOns { get; set; } = new();

    /// <summary>
    /// Gets the total price of the item including selected add-ons.
    /// Price calculation: (UnitPrice + Sum of AddOn prices) * Quantity
    /// </summary>
    public decimal TotalPrice => (UnitPrice + AddOns.Sum(a => a.Price)) * Quantity;
}
