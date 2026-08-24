using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Entities;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Maps phone numbers dynamically to tenants for incoming Voice IVR routing.
/// </summary>
public class TenantPhoneMapping : AuditableEntity
{
    /// <summary>
    /// Gets or sets the phone number assigned to the tenant.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the associated tenant identifier.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the linked tenant entity.
    /// </summary>
    public Tenant? Tenant { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the mapping is currently active.
    /// </summary>
    public bool IsActive { get; set; } = true;
}
