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
    /// Seeds initial roles and administrative/owner accounts.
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
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };

                await context.Users.AddRangeAsync(adminUser, ownerUser);
                await context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred during database seeding.");
            throw;
        }
    }
}
