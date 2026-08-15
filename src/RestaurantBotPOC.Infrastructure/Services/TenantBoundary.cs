using System;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Infrastructure.Services;

/// <summary>
/// Scoped manager to establish explicit tenant execution boundaries.
/// </summary>
public class TenantBoundary : ITenantBoundary
{
    private readonly ITenantContext _tenantContext;

    public TenantBoundary(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    public IDisposable BeginScope(Guid tenantId)
    {
        return new TenantContextScope(_tenantContext, tenantId);
    }

    private class TenantContextScope : IDisposable
    {
        private readonly ITenantContext _tenantContext;
        private readonly Guid? _previousTenantId;

        public TenantContextScope(ITenantContext tenantContext, Guid tenantId)
        {
            _tenantContext = tenantContext;
            _previousTenantId = tenantContext.TenantId;
            _tenantContext.SetTenantId(tenantId);
        }

        public void Dispose()
        {
            _tenantContext.SetTenantId(_previousTenantId);
        }
    }
}
