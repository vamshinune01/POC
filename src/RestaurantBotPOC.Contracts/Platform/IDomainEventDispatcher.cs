namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// Publishes an in-process domain event to every registered IDomainEventHandler&lt;TEvent&gt;
/// (Phase 4 Step E, frozen architecture §21 - "Start with in-process domain events"). Deliberately
/// not backed by a message broker - not justified at this volume/durability/scale, per the same
/// section's own guidance.
/// </summary>
public interface IDomainEventDispatcher
{
    Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default);
}
