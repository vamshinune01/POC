using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Application.Services.AITools;

/// <summary>
/// Shared by every AI tool: the tenantId a tool receives comes from the orchestrator, which took
/// it from the already-authorized IConversationContext (Sec 43, "AI requests inherit the
/// already-authorized tenant context"). This establishes ITenantContext for the downstream
/// Application services the tool calls, and fails closed if a context was already set to a
/// *different* tenant rather than silently trusting whichever value arrived last.
/// </summary>
public static class AIToolTenantGuard
{
    public static void EnsureTenantContext(ITenantContext tenantContext, Guid tenantId)
    {
        if (!tenantContext.TenantId.HasValue)
        {
            tenantContext.SetTenantId(tenantId);
            return;
        }

        if (tenantContext.TenantId.Value != tenantId)
        {
            throw new InvalidOperationException(
                "AI tool invoked with a tenantId that does not match the already-established tenant context.");
        }
    }
}
