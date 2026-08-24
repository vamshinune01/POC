using System.Text.Json;
using Modules.Restaurant.Application.Interfaces;
using Platform.Application.Interfaces;
using RestaurantBotPOC.Contracts.Platform;

namespace Modules.Restaurant.Application.Events.Handlers;

public class AuditOrderCreatedHandler : IDomainEventHandler<OrderCreatedEvent>
{
    private readonly IAuditService _auditService;

    public AuditOrderCreatedHandler(IAuditService auditService)
    {
        _auditService = auditService;
    }

    public Task HandleAsync(OrderCreatedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var detailsJson = JsonSerializer.Serialize(new
        {
            domainEvent.OrderNumber,
            domainEvent.TotalAmount,
            domainEvent.RestaurantCustomerId
        });

        return _auditService.RecordAsync(
            domainEvent.TenantId,
            actorType: "System",
            actorId: null,
            action: "Order.Created",
            entityType: "Order",
            entityId: domainEvent.OrderId,
            detailsJson: detailsJson,
            correlationId: domainEvent.CorrelationId,
            cancellationToken);
    }
}
