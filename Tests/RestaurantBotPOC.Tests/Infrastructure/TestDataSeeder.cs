using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Tests.Infrastructure;

/// <summary>
/// Minimal, valid entity graphs for integration tests. Inserts bypass the tenant query filter
/// (filters only apply to reads), so these can be created directly regardless of ambient tenant
/// context.
/// </summary>
public static class TestDataSeeder
{
    public static async Task<Platform.Core.Entities.Tenant> CreateTenantAsync(RestaurantBotPOCDbContext db, string name)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var tenant = new Platform.Core.Entities.Tenant
        {
            Name = $"{name} {suffix}",
            Slug = name.ToLowerInvariant().Replace(" ", "-") + "-" + suffix,
            PhoneNumber = "555-000-0000",
            Email = $"{Guid.NewGuid():N}@test.local",
            Currency = "USD",
            Status = "Active",
            IsActive = true
        };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();
        return tenant;
    }

    public static async Task<RestaurantCustomer> CreateCustomerAsync(RestaurantBotPOCDbContext db, Guid tenantId)
    {
        var customer = new RestaurantCustomer
        {
            TenantId = tenantId,
            FirstName = "Test",
            LastName = "Customer",
            PhoneNumber = "555-111-2222",
            Email = $"{Guid.NewGuid():N}@test.local"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return customer;
    }

    public static async Task<MenuItem> CreateMenuItemAsync(RestaurantBotPOCDbContext db, Guid tenantId)
    {
        var category = new MenuCategory
        {
            TenantId = tenantId,
            Name = "Test Category",
            IsActive = true
        };
        db.MenuCategories.Add(category);
        await db.SaveChangesAsync();

        var menuItem = new MenuItem
        {
            TenantId = tenantId,
            CategoryId = category.Id,
            Name = "Test Item",
            Price = 9.99m,
            IsAvailable = true
        };
        db.MenuItems.Add(menuItem);
        await db.SaveChangesAsync();
        return menuItem;
    }

    /// <summary>
    /// TenantMembership's "xmin" shadow property is configured with IsRowVersion() for Postgres's
    /// native system column, which EF Core therefore excludes from generated INSERT statements
    /// (it expects the database to populate it) - SQLite has no such column, so a normal
    /// Add()+SaveChangesAsync() insert always leaves it NULL and fails the NOT NULL constraint.
    /// Inserting via raw SQL sidesteps EF's generated-column handling entirely, without touching
    /// the real (correct, Postgres-specific) entity configuration.
    /// </summary>
    public static async Task<TenantMembership> CreateTenantMembershipAsync(RestaurantBotPOCDbContext db, Guid userId, Guid tenantId, string role)
    {
        var membership = new TenantMembership
        {
            UserId = userId,
            TenantId = tenantId,
            Role = role,
            Status = "Active",
            CreatedDate = DateTime.UtcNow,
            CreatedBy = "Test",
            CreatedAt = DateTime.UtcNow
        };

        await db.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO ""TenantMemberships""
                (""Id"", ""UserId"", ""TenantId"", ""Role"", ""Status"", ""CreatedAt"", ""CreatedDate"", ""CreatedBy"", ""IsDeleted"", ""xmin"")
            VALUES
                ({membership.Id}, {userId}, {tenantId}, {role}, {"Active"}, {membership.CreatedAt}, {membership.CreatedDate}, {"Test"}, {false}, {1})");

        return membership;
    }
}
