using Microsoft.EntityFrameworkCore;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database queries for CustomerOtp entities.
/// </summary>
public class CustomerOtpRepository : GenericRepository<CustomerOtp>, ICustomerOtpRepository
{
    public CustomerOtpRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<int> PurgeExpiredAsync(DateTime expiredBefore, int maxRowsPerRun, CancellationToken cancellationToken = default)
    {
        var idsToDelete = await DbSet
            .IgnoreQueryFilters()
            .Where(o => o.ExpiresAt < expiredBefore)
            .OrderBy(o => o.Id)
            .Select(o => o.Id)
            .Take(maxRowsPerRun)
            .ToListAsync(cancellationToken);

        if (idsToDelete.Count == 0)
        {
            return 0;
        }

        return await DbSet
            .IgnoreQueryFilters()
            .Where(o => idsToDelete.Contains(o.Id))
            .ExecuteDeleteAsync(cancellationToken);
    }
}
