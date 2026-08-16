using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Platform.Core.Enums;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements <see cref="IPlatformPaymentService"/> by resolving the tenant's configured payment
/// Integration (Phase 4 Step 6.1) and delegating to the matching <see cref="IPaymentAdapter"/>.
/// No real adapter is registered yet, so a charge cannot actually succeed today - that's the
/// honest current state, not a bug.
/// </summary>
public class PlatformPaymentService : IPlatformPaymentService
{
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
        if (integration == null)
        {
            return new PaymentResult(false, string.Empty, "No active payment integration configured for this tenant.");
        }

        if (!_adaptersByProvider.TryGetValue(integration.Provider, out var adapter))
        {
            return new PaymentResult(false, string.Empty, $"No payment adapter registered for provider '{integration.Provider}'.");
        }

        var pipeline = _pipelineFactory.GetPipeline(tenantId, IntegrationType.Payment, integration.Provider);
        return await pipeline.ExecuteAsync(
            async ct => await adapter.ChargeAsync(tenantId, amount, currency, metadata, ct), cancellationToken);
    }
}
