using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to Customer entities.
/// </summary>
public interface ICustomerRepository : IGenericRepository<Customer>
{
    /// <summary>
    /// Checks if a customer with the specified email exists within a restaurant.
    /// </summary>
    Task<bool> ExistsByEmailAsync(string email, Guid restaurantId);
}
