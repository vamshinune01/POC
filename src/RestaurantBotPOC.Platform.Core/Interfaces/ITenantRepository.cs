using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Platform.Core.Interfaces;

/// <summary>
/// Defines database queries and checks specific to Tenant profiles.
/// </summary>
public interface ITenantRepository : IGenericRepository<Tenant>
{
    /// <summary>
    /// Checks if a tenant with the specified unique identifier exists.
    /// </summary>
    Task<bool> ExistsAsync(Guid id);

    /// <summary>
    /// Checks if a tenant with the specified name exists (with an optional ID exclusion for updates).
    /// </summary>
    Task<bool> ExistsByNameAsync(string name, Guid? excludeId = null);
}
