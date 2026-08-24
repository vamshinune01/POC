namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// Optional capability (Phase 4 Step 6.3): a payment/notification provider that receives
/// asynchronous webhooks implements this alongside its adapter interface. Deliberately separate
/// from IPaymentAdapter/INotificationAdapter rather than a member on them - a synchronous provider
/// (like the Mock adapter) has no webhooks and shouldn't need to implement dummy verification
/// logic just to satisfy an interface it doesn't use.
/// </summary>
public interface IWebhookVerifier
{
    string ProviderName { get; }

    /// <summary>
    /// Verifies the raw request body actually came from this provider. credentialReference is
    /// passed through exactly as stored on the tenant's Integration row (opaque - "only a real
    /// adapter interprets this", same as Integration.SettingsJson) - a real adapter resolves
    /// whatever it needs (a signing secret, typically) from it.
    /// </summary>
    bool VerifySignature(string rawPayload, IReadOnlyDictionary<string, string> headers, string? credentialReference);

    /// <summary>
    /// Extracts the provider's own unique event identifier from an already-verified payload, for
    /// idempotency dedup. Returns null if the payload doesn't contain one the verifier recognizes.
    /// </summary>
    string? ExtractEventId(string rawPayload);

    /// <summary>
    /// Extracts the provider's opaque event type string (e.g. "charge.succeeded") from an
    /// already-verified payload, for audit/downstream handler routing.
    /// </summary>
    string? ExtractEventType(string rawPayload);
}
