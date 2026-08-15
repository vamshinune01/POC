namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Records platform/module audit events (Phase 3 Step 5.5) in a standard format, usable by any
/// module without importing another module's types.
/// </summary>
public interface IAuditService
{
    Task RecordAsync(
        Guid tenantId,
        string actorType,
        Guid? actorId,
        string action,
        string entityType,
        Guid? entityId,
        string? detailsJson = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
