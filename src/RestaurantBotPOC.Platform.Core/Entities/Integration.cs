using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Enums;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// A tenant's configuration for one external integration category (Phase 4 Step 6.1) - "Tenant
/// Payment Configuration" and its Notification/ExternalBusinessSystem/AIProvider equivalents, per
/// frozen_architecture Sec 17: Industry Module -> IPaymentService -> Tenant Payment Configuration
/// -> Adapter -> Provider. Deliberately unrelated to Platform Billing (PricingPlan/Invoice/etc.) -
/// this is "what the tenant's customer pays the tenant", not "what the tenant owes the platform".
/// </summary>
public class Integration : AuditableEntity
{
    public Guid TenantId { get; set; }

    public IntegrationType Type { get; set; }

    /// <summary>
    /// Gets or sets the provider name (e.g. what a real adapter would match on). Deliberately a
    /// plain string, not a registry - naming real providers is the adapter's job, not the
    /// registry's, and none exist yet.
    /// </summary>
    public string Provider { get; set; } = string.Empty;

    public IntegrationStatus Status { get; set; } = IntegrationStatus.Inactive;

    /// <summary>
    /// Gets or sets a reference to where the actual credential lives (e.g. a future secret
    /// manager key path) - never the credential itself. "Credentials are referenced, not
    /// exposed."
    /// </summary>
    public string? CredentialReference { get; set; }

    /// <summary>
    /// Gets or sets opaque provider-specific configuration. Only a real adapter interprets this -
    /// the registry never reads into it.
    /// </summary>
    public string? SettingsJson { get; set; }
}
