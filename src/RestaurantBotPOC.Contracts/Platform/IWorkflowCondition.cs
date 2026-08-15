namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// A named, pluggable condition a WorkflowDefinition can reference by name. Industry modules
/// implement this; the platform's workflow engine resolves and evaluates it by name.
/// </summary>
public interface IWorkflowCondition
{
    string Name { get; }

    Task<bool> EvaluateAsync(WorkflowExecutionContext context, CancellationToken cancellationToken = default);
}
