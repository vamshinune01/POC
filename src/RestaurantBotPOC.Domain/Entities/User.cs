using RestaurantBotPOC.Domain.Common;

namespace RestaurantBotPOC.Domain.Entities;

/// <summary>
/// Represents a user within the ordering system.
/// </summary>
public class User : AuditableEntity
{
    /// <summary>
    /// Gets or sets the username.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the hashed password.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the cryptographic salt used for hashing.
    /// </summary>
    public string Salt { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the associated role identifier.
    /// </summary>
    public Guid RoleId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the role assigned to the user.
    /// </summary>
    public Role Role { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated restaurant identifier.
    /// </summary>
    public Guid? RestaurantId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the restaurant the user belongs to.
    /// </summary>
    public Restaurant? Restaurant { get; set; }
}
