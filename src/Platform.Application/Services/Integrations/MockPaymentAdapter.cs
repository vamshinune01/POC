using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Contracts.Platform;

namespace Platform.Application.Services.Integrations;

/// <summary>
/// Default payment provider (Phase 4 Step 6.2 placeholder): always "succeeds" without touching any
/// real payment rail. This is the provider a tenant gets automatically when they haven't configured
/// a real one (see PlatformPaymentService's fallback) - the point is that swapping in a real
/// provider later is "register a real Integration row for that tenant", not a code change here.
/// Never becomes the active provider for a tenant that has configured a real one.
/// </summary>
public class MockPaymentAdapter : IPaymentAdapter
{
    private readonly ILogger<MockPaymentAdapter> _logger;

    public MockPaymentAdapter(ILogger<MockPaymentAdapter> logger)
    {
        _logger = logger;
    }

    public string ProviderName => "Mock";

    public Task<PaymentResult> ChargeAsync(
        Guid tenantId, decimal amount, string currency, IDictionary<string, string> metadata, CancellationToken cancellationToken = default)
    {
        var reference = $"MOCK-{Guid.NewGuid():N}";
        _logger.LogInformation(
            "Mock payment charge: TenantId={TenantId}, Amount={Amount} {Currency}, Reference={Reference}",
            tenantId, amount, currency, reference);

        return Task.FromResult(new PaymentResult(true, reference, null));
    }
}
