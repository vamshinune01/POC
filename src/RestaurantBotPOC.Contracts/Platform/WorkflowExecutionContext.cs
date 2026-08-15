namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// Data passed into a workflow run - what a condition evaluates against and what an action can
/// act on.
/// </summary>
public record WorkflowExecutionContext(Guid TenantId, string TriggerType, string? TriggerDataJson);
