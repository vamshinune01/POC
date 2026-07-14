using System.Reflection;
using Microsoft.EntityFrameworkCore;
using RestaurantBotPOC.Domain.Common;
using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Context;

/// <summary>
/// Database context mapping domain models to database tables.
/// </summary>
public class RestaurantBotPOCDbContext : DbContext
{
    public RestaurantBotPOCDbContext(DbContextOptions<RestaurantBotPOCDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<SpiceLevel> SpiceLevels => Set<SpiceLevel>();
    public DbSet<MenuItemSpiceLevel> MenuItemSpiceLevels => Set<MenuItemSpiceLevel>();
    public DbSet<AddOn> AddOns => Set<AddOn>();
    public DbSet<MenuItemAddOn> MenuItemAddOns => Set<MenuItemAddOn>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<CartItemAddOn> CartItemAddOns => Set<CartItemAddOn>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderItemAddOn> OrderItemAddOns => Set<OrderItemAddOn>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<BotSession> BotSessions => Set<BotSession>();
    public DbSet<RestaurantPhoneMapping> RestaurantPhoneMappings => Set<RestaurantPhoneMapping>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Load entity configurations from the current assembly
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedDate = DateTime.UtcNow;
                    entry.Entity.CreatedBy = "System"; // Fallback system audit info
                    entry.Entity.IsDeleted = false;
                    break;

                case EntityState.Modified:
                    entry.Entity.ModifiedDate = DateTime.UtcNow;
                    entry.Entity.ModifiedBy = "System";
                    break;
                
                case EntityState.Deleted:
                    // Soft-delete interceptor
                    entry.State = EntityState.Modified;
                    entry.Entity.IsDeleted = true;
                    entry.Entity.ModifiedDate = DateTime.UtcNow;
                    entry.Entity.ModifiedBy = "System";
                    break;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
