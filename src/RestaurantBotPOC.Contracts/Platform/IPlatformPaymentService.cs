namespace RestaurantBotPOC.Contracts.Platform;

public record PaymentResult(bool Succeeded, string ProviderReference, string? FailureReason);

/// <summary>
/// Platform-level payment contract, industry-agnostic. Deliberately decoupled from any industry
/// module's own Order/PaymentMethod types - an industry module's payment service implements this
/// on top of its own domain concepts rather than this contract depending on them.
/// </summary>
public interface IPlatformPaymentService
{
    Task<PaymentResult> ChargeAsync(Guid tenantId, decimal amount, string currency, IDictionary<string, string> metadata, CancellationToken cancellationToken = default);
}
