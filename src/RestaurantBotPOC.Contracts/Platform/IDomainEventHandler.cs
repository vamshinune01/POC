namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// A handler that reacts to one domain event type (Phase 4 Step E, frozen architecture §21).
/// Multiple handlers may subscribe to the same event type - each is resolved and invoked
/// independently by IDomainEventDispatcher.
/// </summary>
public interface IDomainEventHandler<in TEvent>
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken = default);
}
