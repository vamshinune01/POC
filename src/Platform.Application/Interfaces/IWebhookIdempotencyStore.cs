using RestaurantBotPOC.Platform.Core.Enums;

namespace Platform.Application.Interfaces;

/// <summary>
/// Claims a (provider, providerEventId) pair for processing exactly once (Phase 4 Step 6.3).
/// </summary>
public interface IWebhookIdempotencyStore
{
    /// <summary>
    /// Attempts to record this event as claimed. Returns true the first time (caller should
    /// process it), false if it's already been claimed (caller should treat it as a no-op success
    /// - webhook replay must not create duplicate business effects).
    /// </summary>
    Task<bool> TryClaimAsync(
        Guid tenantId,
        IntegrationType integrationType,
        string provider,
        string providerEventId,
        string? eventType,
        CancellationToken cancellationToken = default);
}
