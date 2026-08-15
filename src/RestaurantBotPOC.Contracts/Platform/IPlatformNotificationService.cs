namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// Platform-level notification contract, industry-agnostic. An industry module's own notification
/// service (e.g. Restaurant's order-created/issue-reported notifications) implements this on top
/// of its own event types rather than this contract depending on them.
/// </summary>
public interface IPlatformNotificationService
{
    Task NotifyAsync(Guid tenantId, string eventType, IDictionary<string, string> payload, CancellationToken cancellationToken = default);
}
