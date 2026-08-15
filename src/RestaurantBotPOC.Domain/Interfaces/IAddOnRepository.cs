using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Domain.Interfaces;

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
