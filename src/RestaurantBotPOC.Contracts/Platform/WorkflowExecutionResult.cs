namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// The outcome of a single WorkflowDefinition run. A narrow, purpose-built shape rather than the
/// full persisted WorkflowExecution entity - Contracts is a zero-dependency leaf project and
/// doesn't reference Platform.Core.
/// </summary>
public record WorkflowExecutionResult(Guid ExecutionId, bool Succeeded, string? ErrorMessage);
