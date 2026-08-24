using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Entities;

namespace Modules.Restaurant.Domain.Entities;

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
    /// Gets or sets the associated restaurant customer identifier.
    /// </summary>
    public Guid RestaurantCustomerId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the customer who owns this cart.
    /// </summary>
    public RestaurantCustomer RestaurantCustomer { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated tenant identifier.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the tenant this cart belongs to.
    /// </summary>
    public Tenant Tenant { get; set; } = null!;

    /// <summary>
    /// Gets or sets the list of items in the cart.
    /// </summary>
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
}
