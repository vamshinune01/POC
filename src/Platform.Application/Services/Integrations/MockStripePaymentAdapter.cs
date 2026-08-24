using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Contracts.Platform;

namespace Platform.Application.Services.Integrations;

/// <summary>
/// A "Stripe" payment provider a tenant can select today without any real Stripe account,
/// credentials, or billing - shaped like Stripe's actual response (a "pi_..." PaymentIntent
/// reference) so tenant-facing order/receipt data already looks right, but every charge is faked
/// locally, exactly like <see cref="MockPaymentAdapter"/>. Swapping in a real StripePaymentAdapter
/// later is registering it under the same "Stripe" provider name in DI - PlatformPaymentService,
/// the Integration row, and everything upstream of IPaymentAdapter stays untouched.
/// </summary>
public class MockStripePaymentAdapter : IPaymentAdapter
{
    private readonly ILogger<MockStripePaymentAdapter> _logger;

    public MockStripePaymentAdapter(ILogger<MockStripePaymentAdapter> logger)
    {
        _logger = logger;
    }

    public string ProviderName => "Stripe";

    public Task<PaymentResult> ChargeAsync(
        Guid tenantId, decimal amount, string currency, IDictionary<string, string> metadata, CancellationToken cancellationToken = default)
    {
        var reference = $"pi_mock_{Guid.NewGuid():N}";
        _logger.LogInformation(
            "Mock Stripe payment charge: TenantId={TenantId}, Amount={Amount} {Currency}, PaymentIntent={Reference}",
            tenantId, amount, currency, reference);

        return Task.FromResult(new PaymentResult(true, reference, null));
    }
}
