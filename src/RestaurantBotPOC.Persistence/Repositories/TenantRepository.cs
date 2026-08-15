using Microsoft.EntityFrameworkCore;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database read/write queries for Tenant entities.
/// </summary>
public class TenantRepository : GenericRepository<Tenant>, ITenantRepository
{
    public TenantRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<bool> ExistsAsync(Guid id)
    {
        return await DbSet.AnyAsync(r => r.Id == id);
    }

    public async Task<bool> ExistsByNameAsync(string name, Guid? excludeId = null)
    {
        if (excludeId.HasValue)
        {
            return await DbSet.AnyAsync(r => r.Name.ToLower() == name.ToLower() && r.Id != excludeId.Value);
        }

        return await DbSet.AnyAsync(r => r.Name.ToLower() == name.ToLower());
    }
}
