using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to SpiceLevel entities.
/// </summary>
public interface ISpiceLevelRepository : IGenericRepository<SpiceLevel>
{
    /// <summary>
    /// Checks if a specified SpiceLevel is currently linked/referenced by any active menu items.
    /// </summary>
    Task<bool> IsReferencedAsync(Guid spiceLevelId);
}
