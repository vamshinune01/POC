using Microsoft.EntityFrameworkCore;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database read/write queries for MenuItem entities.
/// </summary>
public class MenuItemRepository : GenericRepository<MenuItem>, IMenuItemRepository
{
    public MenuItemRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<bool> ExistsByNameAsync(string name, Guid categoryId, Guid? excludeId = null)
    {
        if (excludeId.HasValue)
        {
            return await DbSet.AnyAsync(m => m.Name.ToLower() == name.ToLower() 
                                            && m.CategoryId == categoryId 
                                            && m.Id != excludeId.Value);
        }

        return await DbSet.AnyAsync(m => m.Name.ToLower() == name.ToLower() && m.CategoryId == categoryId);
    }

    public async Task<IReadOnlyList<MenuItem>> GetByCategoryAsync(Guid categoryId)
    {
        return await DbSet
            .Include(m => m.MenuItemSpiceLevels)
                .ThenInclude(ms => ms.SpiceLevel)
            .Include(m => m.MenuItemAddOns)
                .ThenInclude(ma => ma.AddOn)
            .Where(m => m.CategoryId == categoryId)
            .OrderBy(m => m.DisplayOrder)
            .ToListAsync();
    }

    public async Task<bool> HasActiveItemsAsync(Guid categoryId)
    {
        return await DbSet.AnyAsync(m => m.CategoryId == categoryId && m.IsAvailable);
    }
}
