using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Entities;
using Modules.Restaurant.Domain.Enums;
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

            // Seed Tenant
            var demoRestaurantId = Guid.Parse("C3333333-3333-3333-3333-333333333333");
            var hasRestaurants = await context.Tenants.IgnoreQueryFilters().AnyAsync();
            if (!hasRestaurants)
            {
                logger.LogInformation("Seeding default restaurant...");
                var restaurant = new Tenant
                {
                    Id = demoRestaurantId,
                    Name = "Demo Indian Kitchen",
                    Description = "Indian Cuisine",
                    PhoneNumber = "555-555-1000",
                    Email = "demo@restaurantbot.com",
                    City = "Dallas",
                    State = "Texas",
                    Country = "USA",
                    Currency = "USD",
                    TimeZone = "Central Standard Time",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };

                var restaurantSettings = new RestaurantTenantSettings
                {
                    TenantId = demoRestaurantId,
                    PickupEnabled = true,
                    PickupPreparationTimeMinutes = 20,
                    TaxPercentage = 8.25m,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };

                await context.Tenants.AddAsync(restaurant);
                await context.RestaurantTenantSettings.AddAsync(restaurantSettings);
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
                    Email = "admin@tenantbot.com",
                    PasswordHash = adminPasswordHash,
                    Salt = adminSalt,
                    GlobalRole = "PlatformAdmin",
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };

                // 2. Tenant Owner User
                var ownerPasswordHash = passwordHasher.HashPassword("OwnerP@ss123", out var ownerSalt);
                var ownerUser = new User
                {
                    Id = Guid.NewGuid(),
                    Username = "owner",
                    Email = "owner@tenantbot.com",
                    PasswordHash = ownerPasswordHash,
                    Salt = ownerSalt,
                    GlobalRole = "None",
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };

                await context.Users.AddRangeAsync(adminUser, ownerUser);
                await context.SaveChangesAsync();

                var ownerMembership = new TenantMembership
                {
                    Id = Guid.NewGuid(),
                    UserId = ownerUser.Id,
                    TenantId = demoRestaurantId,
                    Role = "RestaurantOwner",
                    Status = "Active",
                    CreatedAt = DateTime.UtcNow,
                    JoinedAt = DateTime.UtcNow,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };
                await context.TenantMemberships.AddAsync(ownerMembership);
                await context.SaveChangesAsync();
            }
            else
            {
                // Self-healing: link existing Owner to the Seeded Tenant if not already linked
                var owner = await context.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Email == "owner@tenantbot.com");
                if (owner != null)
                {
                    var hasMembership = await context.TenantMemberships.IgnoreQueryFilters()
                        .AnyAsync(m => m.UserId == owner.Id && m.TenantId == demoRestaurantId);
                    if (!hasMembership)
                    {
                        logger.LogInformation("Self-healing: Linking existing owner user to the seeded restaurant via membership...");
                        var membership = new TenantMembership
                        {
                            Id = Guid.NewGuid(),
                            UserId = owner.Id,
                            TenantId = demoRestaurantId,
                            Role = "RestaurantOwner",
                            Status = "Active",
                            CreatedAt = DateTime.UtcNow,
                            JoinedAt = DateTime.UtcNow,
                            CreatedDate = DateTime.UtcNow,
                            CreatedBy = "System Seeder"
                        };
                        await context.TenantMemberships.AddAsync(membership);
                        await context.SaveChangesAsync();
                    }
                }
            }

            // Seed Spice Levels
            var hasSpice = await context.SpiceLevels.AnyAsync();
            var noneSpiceId = Guid.Parse("11111111-0000-0000-0000-000000000000");
            var mildSpiceId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var mediumSpiceId = Guid.Parse("11111111-2222-2222-2222-222222222222");
            var hotSpiceId = Guid.Parse("11111111-3333-3333-3333-333333333333");
            var extraHotSpiceId = Guid.Parse("11111111-4444-4444-4444-444444444444");

            if (!hasSpice)
            {
                logger.LogInformation("Seeding default spice levels...");
                var spiceLevels = new List<SpiceLevel>
                {
                    new() { Id = noneSpiceId, Name = "None", DisplayOrder = 0, IsActive = true },
                    new() { Id = mildSpiceId, Name = "Mild", DisplayOrder = 1, IsActive = true },
                    new() { Id = mediumSpiceId, Name = "Medium", DisplayOrder = 2, IsActive = true },
                    new() { Id = hotSpiceId, Name = "Hot", DisplayOrder = 3, IsActive = true },
                    new() { Id = extraHotSpiceId, Name = "Extra Hot", DisplayOrder = 4, IsActive = true }
                };
                await context.SpiceLevels.AddRangeAsync(spiceLevels);
                await context.SaveChangesAsync();
            }

            // Seed Menu Category
            var biryaniCategoryId = Guid.Parse("D1111111-1111-1111-1111-111111111111");
            var hasCategories = await context.MenuCategories.IgnoreQueryFilters().AnyAsync(c => c.TenantId == demoRestaurantId);
            if (!hasCategories)
            {
                logger.LogInformation("Seeding default menu category...");
                var category = new MenuCategory
                {
                    Id = biryaniCategoryId,
                    TenantId = demoRestaurantId,
                    Name = "Biryani",
                    Description = "Aromatic rice dishes cooked with spices and meat or vegetables.",
                    DisplayOrder = 0,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };
                await context.MenuCategories.AddAsync(category);
                await context.SaveChangesAsync();
            }

            // Seed Add-Ons
            var eggAddOnId = Guid.Parse("E1111111-1111-1111-1111-111111111111");
            var chickenAddOnId = Guid.Parse("E2222222-2222-2222-2222-222222222222");
            var raitaAddOnId = Guid.Parse("E3333333-3333-3333-3333-333333333333");
            var hasAddOns = await context.AddOns.IgnoreQueryFilters().AnyAsync(a => a.TenantId == demoRestaurantId);
            if (!hasAddOns)
            {
                logger.LogInformation("Seeding default add-ons...");
                var addOns = new List<AddOn>
                {
                    new()
                    {
                        Id = eggAddOnId,
                        TenantId = demoRestaurantId,
                        Name = "Extra Egg",
                        Description = "Add an extra boiled egg to your dish.",
                        Price = 1.50m,
                        IsAvailable = true,
                        DisplayOrder = 0,
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = "System Seeder"
                    },
                    new()
                    {
                        Id = chickenAddOnId,
                        TenantId = demoRestaurantId,
                        Name = "Extra Chicken",
                        Description = "Add extra spiced chicken meat.",
                        Price = 3.50m,
                        IsAvailable = true,
                        DisplayOrder = 1,
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = "System Seeder"
                    },
                    new()
                    {
                        Id = raitaAddOnId,
                        TenantId = demoRestaurantId,
                        Name = "Raita",
                        Description = "Cool yogurt cucumber sauce.",
                        Price = 1.00m,
                        IsAvailable = true,
                        DisplayOrder = 2,
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = "System Seeder"
                    }
                };
                await context.AddOns.AddRangeAsync(addOns);
                await context.SaveChangesAsync();
            }

            // Seed Menu Item (Chicken Dum Biryani)
            var biryaniItemId = Guid.Parse("F1111111-1111-1111-1111-111111111111");
            var hasMenuItems = await context.MenuItems.IgnoreQueryFilters().AnyAsync(m => m.TenantId == demoRestaurantId);
            if (!hasMenuItems)
            {
                logger.LogInformation("Seeding default menu item...");
                var item = new MenuItem
                {
                    Id = biryaniItemId,
                    TenantId = demoRestaurantId,
                    CategoryId = biryaniCategoryId,
                    Name = "Chicken Dum Biryani",
                    Description = "Fragrant long-grain basmati rice layered with spiced chicken, cooked on dum.",
                    ShortDescription = "Fragrant basmati rice with spiced chicken.",
                    Price = 14.99m,
                    PreparationTimeMinutes = 20,
                    IsVegetarian = false,
                    IsVegan = false,
                    IsGlutenFree = true,
                    IsAvailable = true,
                    DisplayOrder = 0,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };

                // Link spice levels (Medium, Hot, Extra Hot)
                item.MenuItemSpiceLevels.Add(new MenuItemSpiceLevel { Id = Guid.NewGuid(), SpiceLevelId = mediumSpiceId, MenuItemId = biryaniItemId });
                item.MenuItemSpiceLevels.Add(new MenuItemSpiceLevel { Id = Guid.NewGuid(), SpiceLevelId = hotSpiceId, MenuItemId = biryaniItemId });
                item.MenuItemSpiceLevels.Add(new MenuItemSpiceLevel { Id = Guid.NewGuid(), SpiceLevelId = extraHotSpiceId, MenuItemId = biryaniItemId });

                // Link add-ons (Extra Egg, Extra Chicken, Raita)
                item.MenuItemAddOns.Add(new MenuItemAddOn { Id = Guid.NewGuid(), AddOnId = eggAddOnId, MenuItemId = biryaniItemId });
                item.MenuItemAddOns.Add(new MenuItemAddOn { Id = Guid.NewGuid(), AddOnId = chickenAddOnId, MenuItemId = biryaniItemId });
                item.MenuItemAddOns.Add(new MenuItemAddOn { Id = Guid.NewGuid(), AddOnId = raitaAddOnId, MenuItemId = biryaniItemId });

                await context.MenuItems.AddAsync(item);
                await context.SaveChangesAsync();
            }

            // Seed RestaurantCustomer and Cart
            var restaurantCustomerId = Guid.Parse("77777777-7777-7777-7777-777777777777");
            var hasCustomer = await context.Customers.IgnoreQueryFilters().AnyAsync(c => c.Id == restaurantCustomerId);
            if (!hasCustomer)
            {
                logger.LogInformation("Seeding sample customer and cart...");
                var customer = new RestaurantCustomer
                {
                    Id = restaurantCustomerId,
                    TenantId = demoRestaurantId,
                    FirstName = "John",
                    LastName = "Smith",
                    PhoneNumber = "5555551111",
                    Email = "john.smith@example.com",
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };
                await context.Customers.AddAsync(customer);

                var cart = new Cart
                {
                    Id = Guid.Parse("88888888-8888-8888-8888-888888888888"),
                    RestaurantCustomerId = restaurantCustomerId,
                    TenantId = demoRestaurantId,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };

                var cartItem = new CartItem
                {
                    Id = Guid.Parse("99999999-9999-9999-9999-999999999999"),
                    CartId = cart.Id,
                    MenuItemId = biryaniItemId,
                    Quantity = 1,
                    UnitPrice = 14.99m,
                    SpiceLevelId = mediumSpiceId,
                    SpecialInstructions = "Extra spicy gravy",
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };

                cartItem.CartItemAddOns.Add(new CartItemAddOn
                {
                    Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                    CartItemId = cartItem.Id,
                    AddOnId = eggAddOnId,
                    Price = 1.50m,
                    CreatedDate = DateTime.UtcNow
                });

                cart.CartItems.Add(cartItem);
                await context.Carts.AddAsync(cart);
                await context.SaveChangesAsync();
            }

            // Seed completed Order for John Smith
            var orderId = Guid.Parse("11112222-3333-4444-5555-666677778888");
            var hasOrder = await context.Orders.IgnoreQueryFilters().AnyAsync(o => o.Id == orderId);
            if (!hasOrder)
            {
                logger.LogInformation("Seeding completed sample order for John Smith...");
                var order = new Order
                {
                    Id = orderId,
                    OrderNumber = "ORD-20260711-0001",
                    TenantId = demoRestaurantId,
                    RestaurantCustomerId = restaurantCustomerId,
                    Subtotal = 14.99m,
                    TaxAmount = 1.36m,
                    TotalAmount = 17.85m,
                    OrderStatus = OrderStatus.Completed,
                    PaymentStatus = PaymentStatus.Completed,
                    PaymentMethod = PaymentMethod.Card,
                    PickupTime = DateTime.UtcNow.AddMinutes(30),
                    CustomerNotes = "Medium spice and extra egg please",
                    CreatedDate = DateTime.UtcNow.AddDays(-1),
                    CreatedBy = "System Seeder"
                };

                var orderItem = new OrderItem
                {
                    Id = Guid.Parse("22223333-4444-5555-6666-777788889999"),
                    OrderId = order.Id,
                    MenuItemId = biryaniItemId,
                    ItemName = "Chicken Dum Biryani",
                    Quantity = 1,
                    UnitPrice = 14.99m,
                    SpiceLevelName = "Medium",
                    SpecialInstructions = "Extra spicy gravy",
                    CreatedDate = DateTime.UtcNow.AddDays(-1)
                };

                orderItem.OrderItemAddOns.Add(new OrderItemAddOn
                {
                    Id = Guid.Parse("33334444-5555-6666-7777-88889999aaaa"),
                    OrderItemId = orderItem.Id,
                    AddOnName = "Extra Egg",
                    Price = 1.50m,
                    CreatedDate = DateTime.UtcNow.AddDays(-1)
                });

                order.OrderItems.Add(orderItem);

                var payment = new Payment
                {
                    Id = Guid.Parse("44445555-6666-7777-8888-9999aaaabbbb"),
                    OrderId = order.Id,
                    TransactionId = "TXN-SEED-TRANSACTION-ID-999",
                    PaymentMethod = PaymentMethod.Card,
                    Amount = 17.85m,
                    PaymentStatus = PaymentStatus.Completed,
                    PaymentDate = DateTime.UtcNow.AddDays(-1),
                    CreatedDate = DateTime.UtcNow.AddDays(-1)
                };

                order.Payment = payment;

                await context.Orders.AddAsync(order);
                await context.SaveChangesAsync();
            }

            // Seed Tenant Phone Mappings
            var hasPhoneMappings = await context.TenantPhoneMappings.AnyAsync();
            if (!hasPhoneMappings)
            {
                logger.LogInformation("Seeding default restaurant phone mappings...");
                var mapping = new TenantPhoneMapping
                {
                    Id = Guid.NewGuid(),
                    TenantId = demoRestaurantId,
                    PhoneNumber = "+14045551111",
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };
                await context.TenantPhoneMappings.AddAsync(mapping);
                await context.SaveChangesAsync();
            }

            // Seed a shared-gateway bot credential (replaces the old global BotIntegration:ApiKey).
            // TenantId is null because this credential fronts phone-routed sessions across
            // whichever tenant a dialed number maps to, matching the existing demo phone mapping.
            var hasBotCredentials = await context.TenantBotCredentials.IgnoreQueryFilters().AnyAsync();
            if (!hasBotCredentials)
            {
                logger.LogInformation("Seeding shared-gateway bot credential...");
                const string demoSharedGatewayKey = "9b29cd72a8294f18f1fce462ff1c9bd9da693b494ebaf13051041f0b3a8533ec";
                var keyHash = Convert.ToHexString(
                    System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(demoSharedGatewayKey)));

                var credential = new TenantBotCredential
                {
                    Id = Guid.NewGuid(),
                    TenantId = null,
                    KeyHash = keyHash,
                    Label = "Demo Shared Voice/IVR Gateway",
                    Status = "Active",
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "System Seeder"
                };
                await context.TenantBotCredentials.AddAsync(credential);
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
