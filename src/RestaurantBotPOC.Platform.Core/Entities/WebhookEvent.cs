using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Enums;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// Records one processed inbound webhook event (Phase 4 Step 6.3). The unique index on
/// (Provider, ProviderEventId) - see WebhookEventConfiguration - is what actually enforces
/// idempotency: a duplicate delivery of the same event fails to insert rather than being silently
/// re-processed. This is the audit trail too, not just a dedup key.
/// </summary>
public class WebhookEvent : AuditableEntity
{
    public Guid TenantId { get; set; }

    public IntegrationType IntegrationType { get; set; }

    public string Provider { get; set; } = string.Empty;

    /// <summary>
    /// The provider's own unique identifier for this event (e.g. Stripe's "evt_..."). Combined
    /// with Provider, this is what "have we already processed this" actually means.
    /// </summary>
    public string ProviderEventId { get; set; } = string.Empty;

    /// <summary>
    /// Opaque, provider-defined event type string (e.g. "charge.succeeded"). Not interpreted here -
    /// only a real adapter/handler knows what it means, same as Integration.SettingsJson.
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    public DateTime ReceivedAt { get; set; }
}
