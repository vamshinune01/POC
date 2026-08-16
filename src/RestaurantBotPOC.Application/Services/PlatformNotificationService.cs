using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Platform.Core.Enums;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements <see cref="IPlatformNotificationService"/> by resolving the tenant's configured
/// notification Integration (Phase 4 Step 6.1) and delegating to the matching
/// <see cref="INotificationAdapter"/>. No real adapter is registered yet, so a notification cannot
/// actually be sent today - that's the honest current state, not a bug.
/// </summary>
public class PlatformNotificationService : IPlatformNotificationService
{
    private readonly IIntegrationRegistry _integrationRegistry;
    private readonly IIntegrationResiliencePipelineFactory _pipelineFactory;
    private readonly Dictionary<string, INotificationAdapter> _adaptersByProvider;

    public PlatformNotificationService(
        IIntegrationRegistry integrationRegistry, IIntegrationResiliencePipelineFactory pipelineFactory, IEnumerable<INotificationAdapter> adapters)
    {
        _integrationRegistry = integrationRegistry;
        _pipelineFactory = pipelineFactory;
        _adaptersByProvider = adapters.ToDictionary(a => a.ProviderName);
    }

    public async Task NotifyAsync(
        Guid tenantId, string eventType, IDictionary<string, string> payload, CancellationToken cancellationToken = default)
    {
        var integration = await _integrationRegistry.GetActiveIntegrationAsync(tenantId, IntegrationType.Notification, cancellationToken);
        if (integration == null)
        {
            throw new InvalidOperationException("No active notification integration configured for this tenant.");
        }

        if (!_adaptersByProvider.TryGetValue(integration.Provider, out var adapter))
        {
            throw new InvalidOperationException($"No notification adapter registered for provider '{integration.Provider}'.");
        }

        var pipeline = _pipelineFactory.GetPipeline(tenantId, IntegrationType.Notification, integration.Provider);
        await pipeline.ExecuteAsync(async ct => await adapter.NotifyAsync(tenantId, eventType, payload, ct), cancellationToken);
    }
}
