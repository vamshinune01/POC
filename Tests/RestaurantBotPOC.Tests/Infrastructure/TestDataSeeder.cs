using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Enums;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Enums;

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

    public static async Task CreateRestaurantTenantSettingsAsync(RestaurantBotPOCDbContext db, Guid tenantId)
    {
        db.RestaurantTenantSettings.Add(new RestaurantTenantSettings
        {
            TenantId = tenantId
        });
        await db.SaveChangesAsync();
    }

    public static async Task<RestaurantCustomer> CreateCustomerAsync(RestaurantBotPOCDbContext db, Guid tenantId, string? phoneNumber = null)
    {
        var customer = new RestaurantCustomer
        {
            TenantId = tenantId,
            FirstName = "Test",
            LastName = "Customer",
            PhoneNumber = phoneNumber ?? $"555-{Guid.NewGuid().ToString("N")[..7]}",
            Email = $"{Guid.NewGuid():N}@test.local"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return customer;
    }

    /// <summary>
    /// Seeds an already-verified, unexpired CustomerOtp row directly - bypasses the HTTP send/
    /// verify flow so tests can set up "this phone is currently verified" state directly.
    /// </summary>
    public static async Task CreateVerifiedOtpAsync(RestaurantBotPOCDbContext db, string phoneNumber, Guid tenantId)
    {
        db.CustomerOtps.Add(new CustomerOtp
        {
            PhoneNumber = phoneNumber,
            TenantId = tenantId,
            OtpCode = "999999",
            IsVerified = true,
            VerifiedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60)
        });
        await db.SaveChangesAsync();
    }

    public static async Task<TenantPhoneMapping> CreatePhoneMappingAsync(RestaurantBotPOCDbContext db, string phoneNumber, Guid tenantId)
    {
        var mapping = new TenantPhoneMapping
        {
            PhoneNumber = phoneNumber,
            TenantId = tenantId,
            IsActive = true
        };
        db.TenantPhoneMappings.Add(mapping);
        await db.SaveChangesAsync();
        return mapping;
    }

    /// <summary>
    /// tenantId null creates a shared-gateway credential; a value creates a tenant-bound one.
    /// Returns the raw (unhashed) key to present as X-Bot-Api-Key.
    /// </summary>
    public static async Task<string> CreateBotCredentialAsync(RestaurantBotPOCDbContext db, Guid? tenantId)
    {
        var rawKey = RestaurantBotPOC.Platform.Core.Common.BotCredentialHasher.GenerateRawKey();
        db.TenantBotCredentials.Add(new TenantBotCredential
        {
            TenantId = tenantId,
            KeyHash = RestaurantBotPOC.Platform.Core.Common.BotCredentialHasher.ComputeHash(rawKey),
            Label = "Test Credential",
            Status = "Active"
        });
        await db.SaveChangesAsync();
        return rawKey;
    }

    public static async Task<Integration> CreateActiveIntegrationAsync(
        RestaurantBotPOCDbContext db, Guid tenantId, IntegrationType type, string provider, string? credentialReference = null)
    {
        var integration = new Integration
        {
            TenantId = tenantId,
            Type = type,
            Provider = provider,
            Status = IntegrationStatus.Active,
            CredentialReference = credentialReference,
            CreatedDate = DateTime.UtcNow,
            CreatedBy = "Test"
        };
        db.Integrations.Add(integration);
        await db.SaveChangesAsync();
        return integration;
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
    /// <summary>
    /// Assigns a tenant to a freshly created single-rate pricing plan and records one usage event
    /// for it, priced at <paramref name="unitPrice"/> per unit of <paramref name="metricType"/> -
    /// the minimal graph BillingService.GenerateInvoiceAsync needs to produce a non-zero invoice.
    /// </summary>
    public static async Task AssignPricingPlanWithUsageAsync(
        RestaurantBotPOCDbContext db, Guid tenantId, string metricType, decimal quantity, decimal unitPrice, DateTime? occurredAt = null)
    {
        var plan = new PricingPlan
        {
            Name = $"Test Plan {Guid.NewGuid():N}",
            Currency = "USD",
            IsActive = true
        };
        db.PricingPlans.Add(plan);
        await db.SaveChangesAsync();

        db.PricingPlanRates.Add(new PricingPlanRate
        {
            PricingPlanId = plan.Id,
            MetricType = metricType,
            UnitPrice = unitPrice
        });

        var tenant = await db.Tenants.IgnoreQueryFilters().FirstAsync(t => t.Id == tenantId);
        tenant.PricingPlanId = plan.Id;

        db.UsageEvents.Add(new UsageEvent
        {
            TenantId = tenantId,
            MetricType = metricType,
            Quantity = quantity,
            Timestamp = occurredAt ?? DateTime.UtcNow,
            CorrelationId = Guid.NewGuid().ToString()
        });

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Seeds a minimal, valid Order for an existing customer - the customer is deliberately never
    /// OTP-verified, since the whole point of some tests using this is to confirm a staff-facing
    /// endpoint does NOT require it (only a customer-self-service endpoint should).
    /// </summary>
    public static async Task<Order> CreateOrderAsync(RestaurantBotPOCDbContext db, Guid tenantId, Guid restaurantCustomerId)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            RestaurantCustomerId = restaurantCustomerId,
            OrderNumber = $"ORD-TEST-{Guid.NewGuid():N}"[..20],
            Subtotal = 10m,
            TaxAmount = 1m,
            TotalAmount = 11m,
            OrderStatus = OrderStatus.New,
            PaymentStatus = PaymentStatus.Completed,
            PaymentMethod = PaymentMethod.Card
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    public static async Task<User> CreateUserAsync(RestaurantBotPOCDbContext db, string? globalRole = "None")
    {
        var user = new User
        {
            Username = $"user-{Guid.NewGuid():N}",
            Email = $"{Guid.NewGuid():N}@test.local",
            PasswordHash = "not-used-in-tests",
            Salt = "not-used-in-tests",
            GlobalRole = globalRole ?? "None"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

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
