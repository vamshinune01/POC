using Microsoft.EntityFrameworkCore;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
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

    public async Task<bool> ExistsByNameAsync(string name, Guid tenantId, Guid? excludeId = null)
    {
        if (excludeId.HasValue)
        {
            return await DbSet.AnyAsync(c => c.Name.ToLower() == name.ToLower() 
                                            && c.TenantId == tenantId 
                                            && c.Id != excludeId.Value);
        }

        return await DbSet.AnyAsync(c => c.Name.ToLower() == name.ToLower() && c.TenantId == tenantId);
    }
}
