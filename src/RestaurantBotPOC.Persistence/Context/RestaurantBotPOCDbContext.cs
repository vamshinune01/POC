using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Persistence.Context;

/// <summary>
/// Database context mapping domain models to database tables.
/// </summary>
public class RestaurantBotPOCDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public RestaurantBotPOCDbContext(
        DbContextOptions<RestaurantBotPOCDbContext> options,
        ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public Guid? CurrentTenantId => _tenantContext.TenantId;

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<TenantMembership> TenantMemberships => Set<TenantMembership>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<SpiceLevel> SpiceLevels => Set<SpiceLevel>();
    public DbSet<MenuItemSpiceLevel> MenuItemSpiceLevels => Set<MenuItemSpiceLevel>();
    public DbSet<AddOn> AddOns => Set<AddOn>();
    public DbSet<MenuItemAddOn> MenuItemAddOns => Set<MenuItemAddOn>();
    public DbSet<RestaurantCustomer> Customers => Set<RestaurantCustomer>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<CartItemAddOn> CartItemAddOns => Set<CartItemAddOn>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderItemAddOn> OrderItemAddOns => Set<OrderItemAddOn>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<BotSession> BotSessions => Set<BotSession>();
    public DbSet<TenantPhoneMapping> TenantPhoneMappings => Set<TenantPhoneMapping>();
    public DbSet<CustomerOtp> CustomerOtps => Set<CustomerOtp>();
    public DbSet<CustomerIssue> CustomerIssues => Set<CustomerIssue>();
    public DbSet<TenantBotCredential> TenantBotCredentials => Set<TenantBotCredential>();
    public DbSet<RestaurantTenantSettings> RestaurantTenantSettings => Set<RestaurantTenantSettings>();
    public DbSet<UsageEvent> UsageEvents => Set<UsageEvent>();
    public DbSet<PricingPlan> PricingPlans => Set<PricingPlan>();
    public DbSet<PricingPlanRate> PricingPlanRates => Set<PricingPlanRate>();
    public DbSet<BillingPeriod> BillingPeriods => Set<BillingPeriod>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Adjustment> Adjustments => Set<Adjustment>();
    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();
    public DbSet<WorkflowExecution> WorkflowExecutions => Set<WorkflowExecution>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<Integration> Integrations => Set<Integration>();
    public DbSet<WebhookEvent> WebhookEvents => Set<WebhookEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Load entity configurations from the current assembly
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        // Apply global query filters after configurations
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var isDeletedProp = entityType.FindProperty("IsDeleted");
            var tenantIdProp = entityType.FindProperty("TenantId");

            var parameter = System.Linq.Expressions.Expression.Parameter(entityType.ClrType, "x");
            System.Linq.Expressions.Expression? filterBody = null;

            // 1. Soft delete filter: !x.IsDeleted
            if (isDeletedProp != null && isDeletedProp.ClrType == typeof(bool))
            {
                var isDeletedMember = System.Linq.Expressions.Expression.Property(parameter, "IsDeleted");
                filterBody = System.Linq.Expressions.Expression.Not(isDeletedMember);
            }

            // 2. Tenant filter: x.TenantId == CurrentTenantId.
            // Deliberately fails closed: when CurrentTenantId is null (no tenant context
            // established for this request/job), (Guid?)x.TenantId == null is never true for
            // any row, so the query returns nothing rather than every tenant's data. Code that
            // legitimately needs to query before tenant context exists (e.g. resolving which
            // tenant owns a dialed phone number or a bot credential) must call
            // FindIgnoringTenantScopeAsync explicitly instead of relying on this filter.
            if (tenantIdProp != null && tenantIdProp.ClrType == typeof(Guid))
            {
                var tenantIdMember = System.Linq.Expressions.Expression.Property(parameter, "TenantId");
                var tenantIdValue = System.Linq.Expressions.Expression.Property(
                    System.Linq.Expressions.Expression.Constant(this),
                    nameof(CurrentTenantId)
                );

                // x.TenantId == CurrentTenantId (convert left side to Guid? to match nullable CurrentTenantId)
                var nullableTenantIdMember = System.Linq.Expressions.Expression.Convert(tenantIdMember, typeof(Guid?));
                var tenantFilter = System.Linq.Expressions.Expression.Equal(nullableTenantIdMember, tenantIdValue);

                if (filterBody == null)
                {
                    filterBody = tenantFilter;
                }
                else
                {
                    filterBody = System.Linq.Expressions.Expression.AndAlso(filterBody, tenantFilter);
                }
            }

            if (filterBody != null)
            {
                var lambda = System.Linq.Expressions.Expression.Lambda(filterBody, parameter);
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
            }
        }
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
