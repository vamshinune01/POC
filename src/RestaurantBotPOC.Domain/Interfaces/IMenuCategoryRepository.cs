using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to MenuCategory entities.
/// </summary>
public interface IMenuCategoryRepository : IGenericRepository<MenuCategory>
{
    /// <summary>
    /// Checks if a menu category with the specified name exists within a restaurant (excluding an optional ID).
    /// </summary>
    Task<bool> ExistsByNameAsync(string name, Guid restaurantId, Guid? excludeId = null);
}
