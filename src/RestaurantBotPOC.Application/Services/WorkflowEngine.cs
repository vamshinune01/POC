using System.Text.Json;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Enums;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements <see cref="IWorkflowEngine"/>: evaluates a WorkflowDefinition's named conditions
/// (AND logic), and if all pass, runs its named actions in sequence. No scheduling, no automatic
/// retries - see IWorkflowEngine's doc comment.
/// </summary>
public class WorkflowEngine : IWorkflowEngine
{
    private readonly IPlatformUnitOfWork _unitOfWork;
    private readonly Dictionary<string, IWorkflowCondition> _conditionsByName;
    private readonly Dictionary<string, IWorkflowAction> _actionsByName;

    public WorkflowEngine(
        IPlatformUnitOfWork unitOfWork,
        IEnumerable<IWorkflowCondition> conditions,
        IEnumerable<IWorkflowAction> actions)
    {
        _unitOfWork = unitOfWork;
        _conditionsByName = conditions.ToDictionary(c => c.Name);
        _actionsByName = actions.ToDictionary(a => a.Name);
    }

    public async Task<WorkflowExecutionResult> ExecuteAsync(
        Guid workflowDefinitionId,
        Guid tenantId,
        string triggerType,
        string? triggerContextJson,
        CancellationToken cancellationToken = default)
    {
        var definition = await _unitOfWork.WorkflowDefinitions.GetByIdAsync(workflowDefinitionId)
            ?? throw new InvalidOperationException($"WorkflowDefinition {workflowDefinitionId} was not found.");

        if (!definition.IsActive)
        {
            throw new InvalidOperationException($"WorkflowDefinition {workflowDefinitionId} is not active.");
        }

        var spec = JsonSerializer.Deserialize<WorkflowDefinitionSpec>(definition.DefinitionJson)
            ?? throw new InvalidOperationException($"WorkflowDefinition {workflowDefinitionId} has an invalid DefinitionJson.");

        var execution = new WorkflowExecution
        {
            WorkflowDefinitionId = definition.Id,
            WorkflowDefinitionVersion = definition.Version,
            TenantId = tenantId,
            TriggerType = triggerType,
            TriggerContextJson = triggerContextJson,
            Status = WorkflowExecutionStatus.Running,
            StartedAt = DateTime.UtcNow
        };
        await _unitOfWork.WorkflowExecutions.AddAsync(execution);

        var context = new WorkflowExecutionContext(tenantId, triggerType, triggerContextJson);
        var log = new List<string>();

        foreach (var conditionName in spec.Conditions)
        {
            if (!_conditionsByName.TryGetValue(conditionName, out var condition))
            {
                return await FailAsync(execution, log, $"Condition '{conditionName}' is not registered.", cancellationToken);
            }

            var passed = await condition.EvaluateAsync(context, cancellationToken);
            log.Add($"Condition '{conditionName}': {(passed ? "passed" : "failed")}");

            if (!passed)
            {
                return await FailAsync(execution, log, $"Condition '{conditionName}' was not met.", cancellationToken);
            }
        }

        foreach (var actionName in spec.Actions)
        {
            if (!_actionsByName.TryGetValue(actionName, out var action))
            {
                return await FailAsync(execution, log, $"Action '{actionName}' is not registered.", cancellationToken);
            }

            try
            {
                await action.ExecuteAsync(context, cancellationToken);
                log.Add($"Action '{actionName}': completed");
            }
            catch (Exception ex)
            {
                log.Add($"Action '{actionName}': threw {ex.GetType().Name}: {ex.Message}");
                return await FailAsync(execution, log, $"Action '{actionName}' failed: {ex.Message}", cancellationToken);
            }
        }

        execution.Status = WorkflowExecutionStatus.Completed;
        execution.CompletedAt = DateTime.UtcNow;
        execution.ExecutionLogJson = JsonSerializer.Serialize(log);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new WorkflowExecutionResult(execution.Id, Succeeded: true, ErrorMessage: null);
    }

    private async Task<WorkflowExecutionResult> FailAsync(
        WorkflowExecution execution, List<string> log, string errorMessage, CancellationToken cancellationToken)
    {
        execution.Status = WorkflowExecutionStatus.Failed;
        execution.CompletedAt = DateTime.UtcNow;
        execution.ExecutionLogJson = JsonSerializer.Serialize(log);
        execution.ErrorMessage = errorMessage;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new WorkflowExecutionResult(execution.Id, Succeeded: false, errorMessage);
    }
}
