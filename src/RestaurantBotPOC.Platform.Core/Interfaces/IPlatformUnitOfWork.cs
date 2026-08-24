using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Platform.Core.Interfaces;

/// <summary>
/// Coordinates access to Platform-owned repositories (identity, tenancy, bot credentials).
/// Industry modules that only need to read a Tenant row should inject
/// <see cref="ITenantRepository"/> directly rather than this whole surface - see
/// <see cref="IRestaurantUnitOfWork"/>'s sibling repositories for the module-owned equivalent.
/// </summary>
public interface IPlatformUnitOfWork
{
    /// <summary>
    /// Gets the repository instance for Users.
    /// </summary>
    IUserRepository Users { get; }

    /// <summary>
    /// Gets the repository instance for Roles.
    /// </summary>
    IGenericRepository<Role> Roles { get; }

    /// <summary>
    /// Gets the repository instance for TenantMemberships.
    /// </summary>
    IGenericRepository<TenantMembership> TenantMemberships { get; }

    /// <summary>
    /// Gets the repository instance for Tenants.
    /// </summary>
    ITenantRepository Tenants { get; }

    /// <summary>
    /// Gets the repository instance for TenantBotCredentials.
    /// </summary>
    IGenericRepository<TenantBotCredential> TenantBotCredentials { get; }

    /// <summary>
    /// Gets the repository instance for UsageEvents.
    /// </summary>
    IGenericRepository<UsageEvent> UsageEvents { get; }

    /// <summary>
    /// Gets the repository instance for PricingPlans.
    /// </summary>
    IGenericRepository<PricingPlan> PricingPlans { get; }

    /// <summary>
    /// Gets the repository instance for PricingPlanRates.
    /// </summary>
    IGenericRepository<PricingPlanRate> PricingPlanRates { get; }

    /// <summary>
    /// Gets the repository instance for BillingPeriods.
    /// </summary>
    IGenericRepository<BillingPeriod> BillingPeriods { get; }

    /// <summary>
    /// Gets the repository instance for Invoices.
    /// </summary>
    IGenericRepository<Invoice> Invoices { get; }

    /// <summary>
    /// Gets the repository instance for InvoiceLines.
    /// </summary>
    IGenericRepository<InvoiceLine> InvoiceLines { get; }

    /// <summary>
    /// Gets the repository instance for Adjustments.
    /// </summary>
    IGenericRepository<Adjustment> Adjustments { get; }

    /// <summary>
    /// Gets the repository instance for WorkflowDefinitions.
    /// </summary>
    IGenericRepository<WorkflowDefinition> WorkflowDefinitions { get; }

    /// <summary>
    /// Gets the repository instance for WorkflowExecutions.
    /// </summary>
    IGenericRepository<WorkflowExecution> WorkflowExecutions { get; }

    /// <summary>
    /// Gets the repository instance for AuditEvents.
    /// </summary>
    IGenericRepository<AuditEvent> AuditEvents { get; }

    /// <summary>
    /// Gets the repository instance for Integrations.
    /// </summary>
    IGenericRepository<Integration> Integrations { get; }

    /// <summary>
    /// Gets the repository instance for WebhookEvents.
    /// </summary>
    IGenericRepository<WebhookEvent> WebhookEvents { get; }

    /// <summary>
    /// Commits all changes made in this unit of work to the database.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
