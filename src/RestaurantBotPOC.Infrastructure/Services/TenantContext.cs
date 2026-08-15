using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Infrastructure.Services;

/// <summary>
/// Scoped implementation of the tenant context.
/// </summary>
public class TenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }

    public void SetTenantId(Guid? tenantId)
    {
        TenantId = tenantId;
    }
}
