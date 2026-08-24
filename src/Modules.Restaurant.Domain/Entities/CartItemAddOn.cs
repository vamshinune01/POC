using RestaurantBotPOC.Platform.Core.Common;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents a selected add-on option for a cart item.
/// </summary>
public class CartItemAddOn : BaseEntity
{
    public CartItemAddOn()
    {
        Id = Guid.Empty; // Overrides BaseEntity Guid.NewGuid() to let EF Core detect it as a new record
        CreatedDate = DateTime.UtcNow;
    }

    /// <summary>
    /// Gets or sets the associated cart item identifier.
    /// </summary>
    public Guid CartItemId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the cart item.
    /// </summary>
    public CartItem CartItem { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated add-on identifier.
    /// </summary>
    public Guid AddOnId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the add-on.
    /// </summary>
    public AddOn AddOn { get; set; } = null!;

    /// <summary>
    /// Gets or sets the price of the add-on at the time of addition.
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Gets or sets the date and time when the add-on was linked to the cart item.
    /// </summary>
    public DateTime CreatedDate { get; set; }
}
