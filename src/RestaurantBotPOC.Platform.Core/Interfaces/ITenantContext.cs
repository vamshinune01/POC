namespace RestaurantBotPOC.Platform.Core.Interfaces;

/// <summary>
/// Defines the scoped contextual boundary for multi-tenancy.
/// </summary>
public interface ITenantContext
{
    /// <summary>
    /// Gets the unique identifier of the currently resolved tenant.
    /// Returns null if executing in a global/platform scope.
    /// </summary>
    Guid? TenantId { get; }

    /// <summary>
    /// Sets or resets the active tenant identifier.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    void SetTenantId(Guid? tenantId);
}
