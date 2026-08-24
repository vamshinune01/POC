using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Platform.Application.Interfaces;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Platform.Core.Enums;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Platform.Api.Controllers;

/// <summary>
/// Receives inbound payment provider webhooks (Phase 4 Step 6.3). Not JWT-authenticated - a
/// webhook has no user session, so trust comes entirely from signature verification against the
/// tenant's own configured provider, never from the request itself. Frozen architecture §26: "The
/// system must not trust a tenantId inside an arbitrary webhook body without independently
/// establishing the integration relationship" - {tenantId} here is the starting point for that
/// verification, not the end of it.
/// </summary>
[ApiController]
[Route("webhooks/payments")]
[AllowAnonymous]
public class PaymentWebhookController : ControllerBase
{
    private readonly IIntegrationRegistry _integrationRegistry;
    private readonly IWebhookIdempotencyStore _idempotencyStore;
    private readonly IAuditService _auditService;
    private readonly IDomainEventDispatcher _domainEventDispatcher;
    private readonly ITenantContext _tenantContext;
    private readonly IReadOnlyDictionary<string, IWebhookVerifier> _verifiersByProvider;
    private readonly ILogger<PaymentWebhookController> _logger;

    public PaymentWebhookController(
        IIntegrationRegistry integrationRegistry,
        IWebhookIdempotencyStore idempotencyStore,
        IAuditService auditService,
        IDomainEventDispatcher domainEventDispatcher,
        ITenantContext tenantContext,
        IEnumerable<IWebhookVerifier> verifiers,
        ILogger<PaymentWebhookController> logger)
    {
        _integrationRegistry = integrationRegistry;
        _idempotencyStore = idempotencyStore;
        _auditService = auditService;
        _domainEventDispatcher = domainEventDispatcher;
        _tenantContext = tenantContext;
        _verifiersByProvider = verifiers.ToDictionary(v => v.ProviderName);
        _logger = logger;
    }

    /// <summary>
    /// {tenantId}/{provider} are both in the route (the URL a real provider is configured to call)
    /// but neither is trusted on its own - the tenant's own Integration record must exist, be
    /// Active, and match the claimed provider before signature verification even runs.
    /// </summary>
    [HttpPost("{tenantId:guid}/{provider}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReceiveAsync(
        [FromRoute] Guid tenantId, [FromRoute] string provider, CancellationToken cancellationToken)
    {
        // No prior middleware establishes tenant context for /webhooks/* (there's no JWT, no bot
        // credential) - the route-supplied tenantId is the only lookup key available. Trusting it
        // this far is safe precisely because the very next line independently verifies it: the
        // request only proceeds if a real, Active Integration exists for this tenant AND its
        // Provider matches the route. An attacker guessing tenant IDs gets 404s, not a bypass.
        _tenantContext.SetTenantId(tenantId);

        var integration = await _integrationRegistry.GetActiveIntegrationAsync(tenantId, IntegrationType.Payment, cancellationToken);
        if (integration == null || !string.Equals(integration.Provider, provider, StringComparison.OrdinalIgnoreCase))
        {
            // Generic 404, not 401/403 - do not confirm or deny which tenants/providers exist to
            // an unauthenticated caller.
            return NotFound();
        }

        if (!_verifiersByProvider.TryGetValue(provider, out var verifier))
        {
            return NotFound();
        }

        Request.EnableBuffering();
        using var reader = new StreamReader(Request.Body, leaveOpen: true);
        var rawPayload = await reader.ReadToEndAsync(cancellationToken);
        Request.Body.Position = 0;

        var headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString());

        if (!verifier.VerifySignature(rawPayload, headers, integration.CredentialReference))
        {
            _logger.LogWarning("Webhook signature verification failed for TenantId={TenantId}, Provider={Provider}.", tenantId, provider);
            return Unauthorized();
        }

        var eventId = verifier.ExtractEventId(rawPayload);
        if (string.IsNullOrWhiteSpace(eventId))
        {
            return BadRequest();
        }

        var eventType = verifier.ExtractEventType(rawPayload);

        var claimed = await _idempotencyStore.TryClaimAsync(
            tenantId, IntegrationType.Payment, provider, eventId, eventType, cancellationToken);
        if (!claimed)
        {
            // Already processed - still 200, so the provider stops retrying. Replay must not
            // create duplicate business effects, and re-running the handlers below would.
            _logger.LogInformation("Duplicate webhook delivery ignored: TenantId={TenantId}, Provider={Provider}, EventId={EventId}.", tenantId, provider, eventId);
            return Ok();
        }

        var correlationId = Guid.NewGuid().ToString();

        await _auditService.RecordAsync(
            tenantId,
            actorType: "Webhook",
            actorId: null,
            action: "PaymentWebhook.Received",
            entityType: "WebhookEvent",
            entityId: null,
            detailsJson: null,
            correlationId: correlationId,
            cancellationToken: cancellationToken);

        await _domainEventDispatcher.PublishAsync(
            new PaymentWebhookReceivedEvent(tenantId, provider, eventId, eventType, rawPayload, correlationId),
            cancellationToken);

        return Ok();
    }
}
