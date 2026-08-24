namespace Modules.Restaurant.Contracts.DTOs.Cart;

/// <summary>
/// Data transfer object representing a selected add-on customization for a cart item.
/// </summary>
public class CartItemAddOnDto
{
    /// <summary>
    /// Gets or sets the add-on identifier.
    /// </summary>
    public Guid AddOnId { get; set; }

    /// <summary>
    /// Gets or sets the add-on name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the price of the add-on at the time of order/cart item addition.
    /// </summary>
    public decimal Price { get; set; }
}
