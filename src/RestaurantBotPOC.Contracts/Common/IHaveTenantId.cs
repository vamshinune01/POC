using System;

namespace RestaurantBotPOC.Contracts.Common;

/// <summary>
/// Defines a contract for requests or objects carrying a tenant identifier.
/// </summary>
public interface IHaveTenantId
{
    /// <summary>
    /// Gets the tenant identifier.
    /// </summary>
    Guid TenantId { get; }
}
