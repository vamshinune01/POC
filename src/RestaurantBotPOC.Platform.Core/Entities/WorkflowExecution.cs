using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Enums;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// One run of a <see cref="WorkflowDefinition"/> - the persisted audit trail for that run
/// (Phase 3 Step 5.3). Tenant-scoped, so it's automatically picked up by the fail-closed tenant
/// query filter.
/// </summary>
public class WorkflowExecution : AuditableEntity
{
    public Guid WorkflowDefinitionId { get; set; }

    /// <summary>
    /// Gets or sets the WorkflowDefinition.Version snapshotted at run time, so later edits to the
    /// definition don't rewrite this execution's history.
    /// </summary>
    public int WorkflowDefinitionVersion { get; set; }

    public Guid TenantId { get; set; }

    public string TriggerType { get; set; } = string.Empty;

    public string? TriggerContextJson { get; set; }

    public WorkflowExecutionStatus Status { get; set; } = WorkflowExecutionStatus.Running;

    public DateTime StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Gets or sets a record of which conditions/actions ran and their results.
    /// </summary>
    public string? ExecutionLogJson { get; set; }

    public string? ErrorMessage { get; set; }
}
