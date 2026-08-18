using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.Platform;

namespace RestaurantBotPOC.Application.Events.Handlers;

public class MeteringOrderCreatedHandler : IDomainEventHandler<OrderCreatedEvent>
{
    private readonly IUsageMeter _usageMeter;

    public MeteringOrderCreatedHandler(IUsageMeter usageMeter)
    {
        _usageMeter = usageMeter;
    }

    public Task HandleAsync(OrderCreatedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        return _usageMeter.RecordAsync(
            domainEvent.TenantId,
            MetricTypes.OrderPlaced,
            quantity: 1,
            correlationId: domainEvent.CorrelationId,
            metadataJson: null,
            cancellationToken);
    }
}
