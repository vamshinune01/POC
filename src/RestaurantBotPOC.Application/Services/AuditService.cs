using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements <see cref="IAuditService"/> as a direct, synchronous write to the AuditEvents table.
/// </summary>
public class AuditService : IAuditService
{
    private readonly IPlatformUnitOfWork _unitOfWork;

    public AuditService(IPlatformUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task RecordAsync(
        Guid tenantId,
        string actorType,
        Guid? actorId,
        string action,
        string entityType,
        Guid? entityId,
        string? detailsJson = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var auditEvent = new AuditEvent
        {
            TenantId = tenantId,
            ActorType = actorType,
            ActorId = actorId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Timestamp = DateTime.UtcNow,
            DetailsJson = detailsJson,
            CorrelationId = correlationId
        };

        await _unitOfWork.AuditEvents.AddAsync(auditEvent);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
