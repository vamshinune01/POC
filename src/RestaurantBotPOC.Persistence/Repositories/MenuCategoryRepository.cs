using Microsoft.EntityFrameworkCore;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database read/write queries for MenuCategory entities.
/// </summary>
public class MenuCategoryRepository : GenericRepository<MenuCategory>, IMenuCategoryRepository
{
    public MenuCategoryRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<bool> ExistsByNameAsync(string name, Guid restaurantId, Guid? excludeId = null)
    {
        if (excludeId.HasValue)
        {
            return await DbSet.AnyAsync(c => c.Name.ToLower() == name.ToLower() 
                                            && c.RestaurantId == restaurantId 
                                            && c.Id != excludeId.Value);
        }

        return await DbSet.AnyAsync(c => c.Name.ToLower() == name.ToLower() && c.RestaurantId == restaurantId);
    }
}
