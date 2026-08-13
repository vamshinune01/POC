using System;
using System.Collections.Generic;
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
    /// Gets or sets the global platform role (PlatformAdmin, PlatformSupport, None).
    /// </summary>
    public string GlobalRole { get; set; } = "None";

    /// <summary>
    /// Gets or sets the collection of tenant memberships for this user.
    /// </summary>
    public ICollection<TenantMembership> TenantMemberships { get; set; } = new List<TenantMembership>();
}
