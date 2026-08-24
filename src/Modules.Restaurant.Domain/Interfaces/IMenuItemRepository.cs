using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to MenuItem entities.
/// </summary>
public interface IMenuItemRepository : IGenericRepository<MenuItem>
{
    /// <summary>
    /// Checks if a menu item with the specified name exists within a category (excluding an optional ID).
    /// </summary>
    Task<bool> ExistsByNameAsync(string name, Guid categoryId, Guid? excludeId = null);

    /// <summary>
    /// Retrieves all active menu items under a category, including their spice levels and add-ons.
    /// </summary>
    Task<IReadOnlyList<MenuItem>> GetByCategoryAsync(Guid categoryId);

    /// <summary>
    /// Checks if active menu items exist under a specified category.
    /// </summary>
    Task<bool> HasActiveItemsAsync(Guid categoryId);
}
