using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Platform.Application.Interfaces;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Enums;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Platform.Application.Services;

/// <summary>
/// Implements <see cref="IWebhookIdempotencyStore"/>. The real enforcement is the unique index on
/// (Provider, ProviderEventId) - see WebhookEventConfiguration - not this class; a check-then-insert
/// is the fast path for the common (non-racing) case, and any failure on the insert itself is
/// treated as "already claimed" rather than propagated, since a webhook idempotency guard should
/// fail toward skipping re-processing, not toward crashing the request. Runs against a fresh scope
/// (same pattern as IntegrationResiliencePipelineFactory) so this never touches the caller's own
/// scoped DbContext/change tracker.
/// </summary>
public class WebhookIdempotencyStore : IWebhookIdempotencyStore
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WebhookIdempotencyStore> _logger;

    public WebhookIdempotencyStore(IServiceScopeFactory scopeFactory, ILogger<WebhookIdempotencyStore> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<bool> TryClaimAsync(
        Guid tenantId,
        IntegrationType integrationType,
        string provider,
        string providerEventId,
        string? eventType,
        CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IPlatformUnitOfWork>();

        // Ignoring tenant scope deliberately: this fresh scope's own ITenantContext is always
        // unset (a new DI scope, not the caller's), and Provider+ProviderEventId is globally
        // unique by design regardless of tenant - the fail-closed tenant filter would otherwise
        // make this check always report "not found" and push every claim through the exception
        // fallback below instead of just genuine races.
        var existing = await unitOfWork.WebhookEvents.FindIgnoringTenantScopeAsync(
            w => w.Provider == provider && w.ProviderEventId == providerEventId);
        if (existing.Count > 0)
        {
            return false;
        }

        try
        {
            await unitOfWork.WebhookEvents.AddAsync(new WebhookEvent
            {
                TenantId = tenantId,
                IntegrationType = integrationType,
                Provider = provider,
                ProviderEventId = providerEventId,
                EventType = eventType ?? string.Empty,
                ReceivedAt = DateTime.UtcNow,
                CreatedBy = "WebhookProcessor",
                CreatedDate = DateTime.UtcNow
            });
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Narrow window: another delivery of the same event won the insert between our check
            // and our own insert. The unique constraint is what actually caught it - this is the
            // safe fallback, not the primary mechanism.
            _logger.LogInformation(
                ex, "Could not claim webhook event (Provider={Provider}, ProviderEventId={ProviderEventId}) - treating as an already-processed duplicate.",
                provider, providerEventId);
            return false;
        }
    }
}
