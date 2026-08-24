namespace Modules.Restaurant.Application.Interfaces;

/// <summary>
/// Syncs a Restaurant order to the tenant's configured external business system (Phase 4 Step 6.5),
/// e.g. a POS or order-management platform. Resolves the tenant's ExternalBusinessSystem Integration
/// and delegates to the matching IOrderProvider.
/// </summary>
public interface IExternalOrderSyncService
{
    Task<string> SyncOrderAsync(Guid tenantId, string orderPayloadJson, CancellationToken cancellationToken = default);
}
