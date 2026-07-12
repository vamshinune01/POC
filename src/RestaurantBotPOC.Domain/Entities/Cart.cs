using RestaurantBotPOC.Domain.Common;

namespace RestaurantBotPOC.Domain.Entities;

/// <summary>
/// Represents a customer's shopping cart.
/// </summary>
public class Cart : AuditableEntity
{
    public Cart()
    {
        Id = Guid.Empty; // Overrides BaseEntity Guid.NewGuid() to let EF Core detect it as a new record
    }

    /// <summary>
    /// Gets or sets the associated customer identifier.
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the customer who owns this cart.
    /// </summary>
    public Customer Customer { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated restaurant identifier.
    /// </summary>
    public Guid RestaurantId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the restaurant this cart belongs to.
    /// </summary>
    public Restaurant Restaurant { get; set; } = null!;

    /// <summary>
    /// Gets or sets the list of items in the cart.
    /// </summary>
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
}
