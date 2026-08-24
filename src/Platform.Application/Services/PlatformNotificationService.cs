using Platform.Application.Interfaces;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Platform.Core.Enums;

namespace Platform.Application.Services;

/// <summary>
/// Implements <see cref="IPlatformNotificationService"/> by resolving the tenant's configured
/// notification Integration (Phase 4 Step 6.1) and delegating to the matching
/// <see cref="INotificationAdapter"/>. A tenant with no notification integration configured falls
/// back to the "Mock" provider, symmetric with <see cref="PlatformPaymentService"/> - see there for
/// why.
/// </summary>
public class PlatformNotificationService : IPlatformNotificationService
{
    private const string DefaultProvider = "Mock";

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
        var providerName = integration?.Provider ?? DefaultProvider;

        if (!_adaptersByProvider.TryGetValue(providerName, out var adapter))
        {
            throw new InvalidOperationException($"No notification adapter registered for provider '{providerName}'.");
        }

        var pipeline = _pipelineFactory.GetPipeline(tenantId, IntegrationType.Notification, providerName);
        await pipeline.ExecuteAsync(async ct => await adapter.NotifyAsync(tenantId, eventType, payload, ct), cancellationToken);
    }
}
