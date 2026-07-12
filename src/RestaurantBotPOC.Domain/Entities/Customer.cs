using RestaurantBotPOC.Domain.Common;

namespace RestaurantBotPOC.Domain.Entities;

/// <summary>
/// Represents a customer registered under a specific restaurant.
/// </summary>
public class Customer : AuditableEntity
{
    /// <summary>
    /// Gets or sets the associated restaurant identifier.
    /// </summary>
    public Guid RestaurantId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the restaurant.
    /// </summary>
    public Restaurant Restaurant { get; set; } = null!;

    /// <summary>
    /// Gets or sets the customer's first name.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the customer's last name.
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the customer's phone number.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the customer's email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the customer's active shopping cart.
    /// </summary>
    public Cart? Cart { get; set; }

    /// <summary>
    /// Gets or sets the collection of orders placed by this customer.
    /// </summary>
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
