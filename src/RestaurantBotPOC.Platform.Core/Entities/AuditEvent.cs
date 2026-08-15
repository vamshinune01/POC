using RestaurantBotPOC.Platform.Core.Common;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// An immutable, append-only audit record (Phase 3 Step 5.5). Never updated or soft-deleted, so
/// this inherits BaseEntity rather than AuditableEntity, same as UsageEvent.
/// </summary>
public class AuditEvent : BaseEntity
{
    /// <summary>
    /// Gets or sets the tenant this event occurred within. Required, not nullable - see
    /// AuditEventConfiguration for why (the automatic tenant query filter only applies to a
    /// non-nullable Guid TenantId).
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets who/what performed the action (e.g. "User", "System", "BotCredential").
    /// </summary>
    public string ActorType { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the identifier of the actor, if any (system-triggered actions have none).
    /// </summary>
    public Guid? ActorId { get; set; }

    /// <summary>
    /// Gets or sets the action that occurred (e.g. "Tenant.Updated").
    /// </summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the type of entity the action targeted (e.g. "Tenant").
    /// </summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the identifier of the entity the action targeted, if applicable.
    /// </summary>
    public Guid? EntityId { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp this event occurred.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Gets or sets optional JSON details for this event.
    /// </summary>
    public string? DetailsJson { get; set; }

    /// <summary>
    /// Gets or sets the correlation identifier tying this event back to the request/operation
    /// that produced it.
    /// </summary>
    public string? CorrelationId { get; set; }
}
