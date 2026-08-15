using RestaurantBotPOC.Platform.Core.Common;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// A versioned, data-driven workflow spec (Phase 3 Step 5.3). Not tenant-scoped - definitions are
/// platform-managed, shared across tenants, same shape as <see cref="PricingPlan"/>.
/// </summary>
public class WorkflowDefinition : AuditableEntity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the industry module that owns this workflow, if any (see
    /// RestaurantBotPOC.Contracts.Common.IndustryIds).
    /// </summary>
    public string? IndustryId { get; set; }

    public int Version { get; set; } = 1;

    public bool IsActive { get; set; } = true;

    public string TriggerType { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the JSON-serialized RestaurantBotPOC.Contracts.Platform.WorkflowDefinitionSpec
    /// (named conditions and actions this workflow evaluates/runs).
    /// </summary>
    public string DefinitionJson { get; set; } = string.Empty;
}
