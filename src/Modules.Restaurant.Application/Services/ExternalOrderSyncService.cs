using Modules.Restaurant.Application.Interfaces;
using Platform.Application.Interfaces;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Platform.Core.Enums;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Implements <see cref="IExternalOrderSyncService"/> by resolving the tenant's configured
/// ExternalBusinessSystem Integration (Phase 4 Step 6.1) and delegating to the matching
/// <see cref="IOrderProvider"/>. No real adapter is registered yet, so an order cannot actually be
/// synced today - that's the honest current state, not a bug.
/// </summary>
public class ExternalOrderSyncService : IExternalOrderSyncService
{
    private readonly IIntegrationRegistry _integrationRegistry;
    private readonly IIntegrationResiliencePipelineFactory _pipelineFactory;
    private readonly Dictionary<string, IOrderProvider> _providersByName;

    public ExternalOrderSyncService(
        IIntegrationRegistry integrationRegistry, IIntegrationResiliencePipelineFactory pipelineFactory, IEnumerable<IOrderProvider> providers)
    {
        _integrationRegistry = integrationRegistry;
        _pipelineFactory = pipelineFactory;
        _providersByName = providers.ToDictionary(p => p.ProviderName);
    }

    public async Task<string> SyncOrderAsync(Guid tenantId, string orderPayloadJson, CancellationToken cancellationToken = default)
    {
        var integration = await _integrationRegistry.GetActiveIntegrationAsync(tenantId, IntegrationType.ExternalBusinessSystem, cancellationToken);
        if (integration == null)
        {
            throw new InvalidOperationException("No active external business-system integration configured for this tenant.");
        }

        if (!_providersByName.TryGetValue(integration.Provider, out var provider))
        {
            throw new InvalidOperationException($"No order provider registered for provider '{integration.Provider}'.");
        }

        var pipeline = _pipelineFactory.GetPipeline(tenantId, IntegrationType.ExternalBusinessSystem, integration.Provider);
        return await pipeline.ExecuteAsync(
            async ct => await provider.CreateOrderAsync(tenantId, orderPayloadJson, ct), cancellationToken);
    }
}
