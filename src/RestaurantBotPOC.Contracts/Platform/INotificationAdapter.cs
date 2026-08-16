namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// A named, pluggable notification provider adapter (Phase 4 Step 6.4). A real provider integration
/// (Twilio, SendGrid, ...) implements this; the platform's IPlatformNotificationService resolves and
/// delegates to it by provider name, so industry code never talks to a provider SDK directly.
/// </summary>
public interface INotificationAdapter
{
    string ProviderName { get; }

    Task NotifyAsync(Guid tenantId, string eventType, IDictionary<string, string> payload, CancellationToken cancellationToken = default);
}
