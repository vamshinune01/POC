namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// A named, pluggable action a WorkflowDefinition can reference by name. Industry modules
/// implement this; the platform's workflow engine resolves and runs it by name. Implementations
/// should be idempotent where they cause side effects - the engine does not retry on failure.
/// </summary>
public interface IWorkflowAction
{
    string Name { get; }

    Task ExecuteAsync(WorkflowExecutionContext context, CancellationToken cancellationToken = default);
}
