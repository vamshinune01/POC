using System;
using RestaurantBotPOC.Domain.Common;

namespace RestaurantBotPOC.Domain.Entities;

/// <summary>
/// Represents the tenant-specific membership of a global user within a restaurant tenant.
/// </summary>
public class TenantMembership : AuditableEntity
{
    /// <summary>
    /// Gets or sets the associated user identifier.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the user.
    /// </summary>
    public User User { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated tenant identifier.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the tenant.
    /// </summary>
    public Tenant Tenant { get; set; } = null!;

    /// <summary>
    /// Gets or sets the role of the user inside this tenant (RestaurantOwner, Manager, Staff).
    /// </summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the membership status (Active, Suspended, Deactivated).
    /// </summary>
    public string Status { get; set; } = "Active";

    /// <summary>
    /// Gets or sets the date and time when the membership was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the date and time when the user was invited.
    /// </summary>
    public DateTime? InvitedAt { get; set; }

    /// <summary>
    /// Gets or sets the date and time when the user joined the tenant.
    /// </summary>
    public DateTime? JoinedAt { get; set; }

    /// <summary>
    /// Gets or sets the date and time when the membership was deactivated.
    /// </summary>
    public DateTime? DeactivatedAt { get; set; }
}
