using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Enums;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements <see cref="IIntegrationRegistry"/> as a direct lookup/upsert against the
/// Integrations table. No network calls, no credential handling beyond storing/returning the
/// opaque CredentialReference string.
/// </summary>
public class IntegrationRegistry : IIntegrationRegistry
{
    private readonly IPlatformUnitOfWork _unitOfWork;

    public IntegrationRegistry(IPlatformUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Integration?> GetActiveIntegrationAsync(Guid tenantId, IntegrationType type, CancellationToken cancellationToken = default)
    {
        var results = await _unitOfWork.Integrations.FindAsync(
            i => i.TenantId == tenantId && i.Type == type && i.Status == IntegrationStatus.Active);
        return results.FirstOrDefault();
    }

    public async Task<Integration> RegisterAsync(
        Guid tenantId,
        IntegrationType type,
        string provider,
        string? credentialReference,
        string? settingsJson,
        CancellationToken cancellationToken = default)
    {
        var existing = (await _unitOfWork.Integrations.FindAsync(i => i.TenantId == tenantId && i.Type == type)).FirstOrDefault();

        if (existing == null)
        {
            var integration = new Integration
            {
                TenantId = tenantId,
                Type = type,
                Provider = provider,
                Status = IntegrationStatus.Active,
                CredentialReference = credentialReference,
                SettingsJson = settingsJson
            };
            await _unitOfWork.Integrations.AddAsync(integration);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return integration;
        }

        existing.Provider = provider;
        existing.Status = IntegrationStatus.Active;
        existing.CredentialReference = credentialReference;
        existing.SettingsJson = settingsJson;
        _unitOfWork.Integrations.Update(existing);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return existing;
    }

    public async Task SetStatusAsync(Guid tenantId, IntegrationType type, IntegrationStatus status, CancellationToken cancellationToken = default)
    {
        var existing = (await _unitOfWork.Integrations.FindAsync(i => i.TenantId == tenantId && i.Type == type)).FirstOrDefault();
        if (existing == null)
        {
            return;
        }

        existing.Status = status;
        _unitOfWork.Integrations.Update(existing);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
