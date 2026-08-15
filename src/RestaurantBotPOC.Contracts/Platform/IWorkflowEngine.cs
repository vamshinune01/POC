namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// Runs a WorkflowDefinition (Phase 3 Step 5.3): evaluates its named conditions, and if all pass,
/// runs its named actions in sequence. No scheduling, no automatic retries - the caller decides
/// when to invoke this and whether to retry a failed run.
/// </summary>
public interface IWorkflowEngine
{
    Task<WorkflowExecutionResult> ExecuteAsync(
        Guid workflowDefinitionId,
        Guid tenantId,
        string triggerType,
        string? triggerContextJson,
        CancellationToken cancellationToken = default);
}
