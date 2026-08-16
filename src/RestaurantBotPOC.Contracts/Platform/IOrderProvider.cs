namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// A named, pluggable external business-system adapter for orders (Phase 4 Step 6.5). A real
/// provider integration (POS, order-management platform, ...) implements this; the Restaurant
/// module's IExternalOrderSyncService resolves and delegates to it by provider name, so industry
/// code never talks to a provider SDK directly.
/// </summary>
public interface IOrderProvider
{
    string ProviderName { get; }

    Task<string> CreateOrderAsync(Guid tenantId, string orderPayloadJson, CancellationToken cancellationToken = default);
    Task<string?> GetOrderStatusAsync(Guid tenantId, string externalOrderReference, CancellationToken cancellationToken = default);
}
