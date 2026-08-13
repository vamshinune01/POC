using System;

namespace RestaurantBotPOC.Infrastructure.Services;

/// <summary>
/// Allows running blocks of code within a specific tenant context boundary.
/// </summary>
public interface ITenantBoundary
{
    /// <summary>
    /// Starts a disposable scope bound to the specified tenant.
    /// </summary>
    IDisposable BeginScope(Guid tenantId);
}
