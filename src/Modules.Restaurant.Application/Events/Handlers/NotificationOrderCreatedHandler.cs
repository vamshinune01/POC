using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Platform;

namespace Modules.Restaurant.Application.Events.Handlers;

/// <summary>
/// Migrated out of OrderService's direct call - the notification concern no longer needs to be
/// known by checkout logic at all, just subscribed to the event.
/// </summary>
public class NotificationOrderCreatedHandler : IDomainEventHandler<OrderCreatedEvent>
{
    private readonly INotificationService _notificationService;

    public NotificationOrderCreatedHandler(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public Task HandleAsync(OrderCreatedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        return _notificationService.NotifyOrderCreatedAsync(domainEvent.OrderId, domainEvent.OrderNumber, domainEvent.TotalAmount);
    }
}
