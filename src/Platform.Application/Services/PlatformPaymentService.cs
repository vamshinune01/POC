using Platform.Application.Interfaces;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Platform.Core.Enums;

namespace Platform.Application.Services;

/// <summary>
/// Implements <see cref="IPlatformPaymentService"/> by resolving the tenant's configured payment
/// Integration (Phase 4 Step 6.1) and delegating to the matching <see cref="IPaymentAdapter"/>.
/// A tenant with no payment integration configured falls back to the "Mock" provider rather than
/// failing - every tenant gets a working (fake) charge out of the box, and configuring a real
/// provider (Stripe, Clover, ...) for that tenant is the only thing that changes which adapter
/// actually runs. No code here changes when a real adapter is added.
/// </summary>
public class PlatformPaymentService : IPlatformPaymentService
{
    private const string DefaultProvider = "Mock";

    private readonly IIntegrationRegistry _integrationRegistry;
    private readonly IIntegrationResiliencePipelineFactory _pipelineFactory;
    private readonly Dictionary<string, IPaymentAdapter> _adaptersByProvider;

    public PlatformPaymentService(
        IIntegrationRegistry integrationRegistry, IIntegrationResiliencePipelineFactory pipelineFactory, IEnumerable<IPaymentAdapter> adapters)
    {
        _integrationRegistry = integrationRegistry;
        _pipelineFactory = pipelineFactory;
        _adaptersByProvider = adapters.ToDictionary(a => a.ProviderName);
    }

    public async Task<PaymentResult> ChargeAsync(
        Guid tenantId, decimal amount, string currency, IDictionary<string, string> metadata, CancellationToken cancellationToken = default)
    {
        var integration = await _integrationRegistry.GetActiveIntegrationAsync(tenantId, IntegrationType.Payment, cancellationToken);
        var providerName = integration?.Provider ?? DefaultProvider;

        if (!_adaptersByProvider.TryGetValue(providerName, out var adapter))
        {
            return new PaymentResult(false, string.Empty, $"No payment adapter registered for provider '{providerName}'.");
        }

        var pipeline = _pipelineFactory.GetPipeline(tenantId, IntegrationType.Payment, providerName);
        return await pipeline.ExecuteAsync(
            async ct => await adapter.ChargeAsync(tenantId, amount, currency, metadata, ct), cancellationToken);
    }
}
