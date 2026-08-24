using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to RestaurantCustomer entities.
/// </summary>
public interface ICustomerRepository : IGenericRepository<RestaurantCustomer>
{
    /// <summary>
    /// Checks if a customer with the specified email exists within a tenant.
    /// </summary>
    Task<bool> ExistsByEmailAsync(string email, Guid tenantId);
}
