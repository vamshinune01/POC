using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Enums;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Resolves a tenant's configured integration for a given category (Phase 4 Step 6.1). Pure
/// configuration lookup/storage - no network calls, no credential validation. A real adapter
/// (not built yet) would use the resolved Integration's Provider/CredentialReference/SettingsJson
/// to actually talk to a provider.
/// </summary>
public interface IIntegrationRegistry
{
    Task<Integration?> GetActiveIntegrationAsync(Guid tenantId, IntegrationType type, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates or updates the tenant's single configuration for this integration type.
    /// </summary>
    Task<Integration> RegisterAsync(
        Guid tenantId,
        IntegrationType type,
        string provider,
        string? credentialReference,
        string? settingsJson,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates only the Status of the tenant's existing integration configuration (Phase 4 Step 6.6
    /// health-state signal). No-op if no configuration exists for this tenant/type.
    /// </summary>
    Task SetStatusAsync(Guid tenantId, IntegrationType type, IntegrationStatus status, CancellationToken cancellationToken = default);
}
