namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// Published (via IDomainEventDispatcher) after a payment webhook has been signature-verified and
/// claimed for idempotent processing - i.e. this is genuinely new, trustworthy data. Industry
/// modules that need to react to it (e.g. update an Order's payment status) register their own
/// IDomainEventHandler&lt;PaymentWebhookReceivedEvent&gt;, the same mechanism OrderCreatedEvent
/// already uses. Deliberately carries the raw payload rather than a parsed shape - only a real
/// adapter's own module knows how to interpret its provider's specific event format; this contract
/// only guarantees the event is authentic and not a replay.
/// </summary>
public record PaymentWebhookReceivedEvent(
    Guid TenantId,
    string Provider,
    string ProviderEventId,
    string? EventType,
    string RawPayload,
    string CorrelationId);
