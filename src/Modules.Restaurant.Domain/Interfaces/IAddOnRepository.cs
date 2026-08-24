using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to AddOn entities.
/// </summary>
public interface IAddOnRepository : IGenericRepository<AddOn>
{
    /// <summary>
    /// Checks if a specified AddOn is currently linked/referenced by any active menu items.
    /// </summary>
    Task<bool> IsReferencedAsync(Guid addOnId);
}
