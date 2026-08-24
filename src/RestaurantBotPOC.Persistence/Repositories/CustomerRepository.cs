using Microsoft.EntityFrameworkCore;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database queries for RestaurantCustomer entities.
/// </summary>
public class CustomerRepository : GenericRepository<RestaurantCustomer>, ICustomerRepository
{
    public CustomerRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<bool> ExistsByEmailAsync(string email, Guid tenantId)
    {
        var normalizedEmail = email.ToLower();
        return await DbSet.AnyAsync(c => c.Email.ToLower() == normalizedEmail && c.TenantId == tenantId && !c.IsDeleted);
    }
}
