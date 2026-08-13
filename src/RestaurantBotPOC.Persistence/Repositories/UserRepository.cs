using Microsoft.EntityFrameworkCore;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements user-specific database read/write queries.
/// </summary>
public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<User?> GetByEmailWithRoleAsync(string email)
    {
        return await DbSet
            .Include(u => u.TenantMemberships)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
    }

    public async Task<User?> GetByUsernameWithRoleAsync(string username)
    {
        return await DbSet
            .Include(u => u.TenantMemberships)
            .FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower());
    }

    public async Task<bool> ExistsByEmailAsync(string email)
    {
        return await DbSet
            .AnyAsync(u => u.Email.ToLower() == email.ToLower());
    }
}
