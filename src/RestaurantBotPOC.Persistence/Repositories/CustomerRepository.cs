using Microsoft.EntityFrameworkCore;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database queries for Customer entities.
/// </summary>
public class CustomerRepository : GenericRepository<Customer>, ICustomerRepository
{
    public CustomerRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<bool> ExistsByEmailAsync(string email, Guid restaurantId)
    {
        var normalizedEmail = email.ToLower();
        return await DbSet.AnyAsync(c => c.Email.ToLower() == normalizedEmail && c.RestaurantId == restaurantId && !c.IsDeleted);
    }
}
