using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Seed;

/// <summary>
/// Handles database seed initialization.
/// </summary>
public static class DatabaseSeeder
{
    /// <summary>
    /// Seeds initial roles, default restaurant, and administrative/owner accounts.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<RestaurantBotPOCDbContext>>();

        try
        {
            // Apply migrations automatically if not already applied
            if ((await context.Database.GetPendingMigrationsAsync()).Any())
            {
                logger.LogInformation("Applying pending database migrations...");
                await context.Database.MigrateAsync();
            }

            // Seed Roles
            var adminRoleId = Guid.Parse("A1111111-1111-1111-1111-111111111111");
            var ownerRoleId = Guid.Parse("B2222222-2222-2222-2222-222222222222");

            var hasRoles = await context.Roles.IgnoreQueryFilters().AnyAsync();
            if (!hasRoles)
            {
                logger.LogInformation("Seeding roles...");
                var roles = new List<Role>
                {
                    new()
                    {
                        Id = adminRoleId,
                        Name = "Admin",
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = "System Seeder"
                    },
                    new()
                    {
                        Id = ownerRoleId,
                        Name = "RestaurantOwner",
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = "System Seeder"
                    }
                };

                await context.Roles.AddRangeAsync(roles);
                await context.SaveChangesAsync();
            }

            // Seed Restaurant
            var demoRestaurantId = Guid.Parse("C3333333-3333-3333-3333-333333333333");
            var hasRestaurants = await context.Restaurants.IgnoreQueryFilters().AnyAsync();
            if (!hasRestaurants)
            {
                logger.LogInformation("Seeding default restaurant...");
                var restaurant = new Restaurant
                {
                    Id = demoRestaurantId,
                    Name = "Demo Indian Kitchen",
                    Description = "Indian Cuisine",
                    PhoneNumber = "555-555-1000",
                    Email = "demo@restaurantbot.com",
                    City = "Dallas",
                    State = "Texas",
                    Country = "USA",
                    PickupEnabled = true,
                    PickupPreparationTimeMinutes = 20,
                    TaxPercentage = 8.25m,
                    Currency = "USD",
                    TimeZone = "Central Standard Time",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };

                await context.Restaurants.AddAsync(restaurant);
                await context.SaveChangesAsync();
            }

            // Seed Users
            var hasUsers = await context.Users.IgnoreQueryFilters().AnyAsync();
            if (!hasUsers)
            {
                logger.LogInformation("Seeding users...");
                
                // 1. Admin User
                var adminPasswordHash = passwordHasher.HashPassword("AdminP@ss123", out var adminSalt);
                var adminUser = new User
                {
                    Id = Guid.NewGuid(),
                    Username = "admin",
                    Email = "admin@restaurantbot.com",
                    PasswordHash = adminPasswordHash,
                    Salt = adminSalt,
                    RoleId = adminRoleId,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };

                // 2. Restaurant Owner User
                var ownerPasswordHash = passwordHasher.HashPassword("OwnerP@ss123", out var ownerSalt);
                var ownerUser = new User
                {
                    Id = Guid.NewGuid(),
                    Username = "owner",
                    Email = "owner@restaurantbot.com",
                    PasswordHash = ownerPasswordHash,
                    Salt = ownerSalt,
                    RoleId = ownerRoleId,
                    RestaurantId = demoRestaurantId, // Associated to Seeded Restaurant
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };

                await context.Users.AddRangeAsync(adminUser, ownerUser);
                await context.SaveChangesAsync();
            }
            else
            {
                // Self-healing: link existing Owner to the Seeded Restaurant if not already linked
                var owner = await context.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.RoleId == ownerRoleId);
                if (owner != null && owner.RestaurantId == null)
                {
                    logger.LogInformation("Self-healing: Linking existing owner user to the seeded restaurant...");
                    owner.RestaurantId = demoRestaurantId;
                    await context.SaveChangesAsync();
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during database seeding.");
            throw;
        }
    }
}
