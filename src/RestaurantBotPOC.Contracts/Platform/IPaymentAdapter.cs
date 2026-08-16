namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// A named, pluggable payment provider adapter (Phase 4 Step 6.2). A real provider integration
/// (Stripe, Clover, ...) implements this; the platform's IPlatformPaymentService resolves and
/// delegates to it by provider name, so industry code never talks to a provider SDK directly.
/// </summary>
public interface IPaymentAdapter
{
    string ProviderName { get; }

    Task<PaymentResult> ChargeAsync(Guid tenantId, decimal amount, string currency, IDictionary<string, string> metadata, CancellationToken cancellationToken = default);
}
