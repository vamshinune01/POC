using System;
using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Entities;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents a customer reported support issue (wrong item, quality issue, missing item, etc.) linked to an order.
/// </summary>
public class CustomerIssue : AuditableEntity
{
    /// <summary>
    /// Gets or sets the associated order identifier.
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the order.
    /// </summary>
    public Order Order { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated tenant identifier.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the tenant.
    /// </summary>
    public Tenant Tenant { get; set; } = null!;

    /// <summary>
    /// Gets or sets the type of the issue (e.g., WrongItem, MissingItem, QualityIssue, DeliveryDelay, Other).
    /// </summary>
    public string IssueType { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the detailed description of the customer's complaint.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the resolution status of the issue (e.g., Open, Investigating, Resolved, Rejected).
    /// </summary>
    public string Status { get; set; } = "Open";

    /// <summary>
    /// Gets or sets any resolution notes provided by the merchant/staff.
    /// </summary>
    public string? ResolutionNotes { get; set; }

    /// <summary>
    /// Gets or sets the timestamp when the issue was resolved.
    /// </summary>
    public DateTime? ResolvedAt { get; set; }
}
