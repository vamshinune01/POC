using Polly;
using RestaurantBotPOC.Platform.Core.Enums;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Builds and caches a timeout + bounded-retry + circuit-breaker pipeline per
/// (tenant, integration type, provider) (Phase 4 Step 6.6). Keying per tenant is what guarantees
/// one tenant's failing provider cannot trip the breaker for another tenant using the same provider.
/// </summary>
public interface IIntegrationResiliencePipelineFactory
{
    ResiliencePipeline GetPipeline(Guid tenantId, IntegrationType type, string provider);
}
