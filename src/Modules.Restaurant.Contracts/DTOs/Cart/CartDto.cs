namespace Modules.Restaurant.Contracts.DTOs.Cart;

/// <summary>
/// Data transfer object representing the shopping cart summary and its items.
/// </summary>
public class CartDto
{
    /// <summary>
    /// Gets or sets the cart identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the associated customer identifier.
    /// </summary>
    public Guid RestaurantCustomerId { get; set; }

    /// <summary>
    /// Gets or sets the associated restaurant identifier.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the list of items in the cart.
    /// </summary>
    public List<CartItemDto> Items { get; set; } = new();

    /// <summary>
    /// Gets the base items subtotal (excluding add-ons).
    /// </summary>
    public decimal Subtotal => Items.Sum(item => item.UnitPrice * item.Quantity);

    /// <summary>
    /// Gets the total price for all selected add-ons.
    /// </summary>
    public decimal AddOnsTotal => Items.Sum(item => item.AddOns.Sum(a => a.Price) * item.Quantity);

    /// <summary>
    /// Gets or sets the tax percentage applied by the restaurant.
    /// </summary>
    public decimal TaxPercentage { get; set; }

    /// <summary>
    /// Gets the calculated tax amount based on (Subtotal + AddOnsTotal).
    /// </summary>
    public decimal Tax => Math.Round((Subtotal + AddOnsTotal) * (TaxPercentage / 100m), 2);

    /// <summary>
    /// Gets the grand total (Subtotal + AddOnsTotal + Tax).
    /// </summary>
    public decimal Total => Subtotal + AddOnsTotal + Tax;
}
