using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Entities;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Restaurant-industry-specific configuration for a Tenant, one row per Tenant. Split out of
/// Tenant in Phase 2 Stage 4 (frozen_architecture v2.0 Step 2.3) so Platform.Core stays free of
/// industry-specific fields.
/// </summary>
public class RestaurantTenantSettings : AuditableEntity
{
    /// <summary>
    /// Gets or sets the identifier of the owning tenant.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the owning tenant.
    /// </summary>
    public Tenant Tenant { get; set; } = null!;

    /// <summary>
    /// Gets or sets a value indicating whether customer pickup ordering is enabled.
    /// </summary>
    public bool PickupEnabled { get; set; }

    /// <summary>
    /// Gets or sets the default food preparation time for pickup orders in minutes.
    /// </summary>
    public int PickupPreparationTimeMinutes { get; set; }

    /// <summary>
    /// Gets or sets the JSON string defining business hours.
    /// </summary>
    public string? BusinessHoursJson { get; set; }

    /// <summary>
    /// Gets or sets the cancellation grace period window in minutes.
    /// </summary>
    public int CancellationWindowMinutes { get; set; } = 2;

    /// <summary>
    /// Gets or sets the sales tax percentage.
    /// </summary>
    public decimal TaxPercentage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the tenant is currently open and accepting orders.
    /// </summary>
    public bool IsOpen { get; set; } = true;

    /// <summary>
    /// Gets or sets a message shown to customers when the tenant is closed.
    /// </summary>
    public string? ClosedMessage { get; set; }
}
