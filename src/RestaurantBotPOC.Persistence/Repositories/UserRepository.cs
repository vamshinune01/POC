using Microsoft.EntityFrameworkCore;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;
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
        // Ignores the tenant filter deliberately: this runs at login, before any tenant context
        // exists, and must discover every tenant the user belongs to (a user can belong to
        // multiple tenants) so they can all become JWT claims. Soft-delete is re-checked manually
        // since IgnoreQueryFilters() bypasses that filter too.
        return await DbSet
            .IgnoreQueryFilters()
            .Include(u => u.TenantMemberships)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && !u.IsDeleted);
    }

    public async Task<User?> GetByUsernameWithRoleAsync(string username)
    {
        return await DbSet
            .IgnoreQueryFilters()
            .Include(u => u.TenantMemberships)
            .FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower() && !u.IsDeleted);
    }

    public async Task<bool> ExistsByEmailAsync(string email)
    {
        return await DbSet
            .AnyAsync(u => u.Email.ToLower() == email.ToLower());
    }
}
