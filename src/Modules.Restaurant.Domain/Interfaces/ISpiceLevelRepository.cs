using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Domain.Interfaces;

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
