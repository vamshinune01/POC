using RestaurantBotPOC.Platform.Core.Common;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// A platform-wide pricing plan any tenant can be assigned to. Not tenant-scoped - this is the
/// shared catalog, not per-tenant data.
/// </summary>
public class PricingPlan : AuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Currency { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<PricingPlanRate> Rates { get; set; } = new List<PricingPlanRate>();
}
