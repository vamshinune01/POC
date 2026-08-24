using RestaurantBotPOC.Platform.Core.Entities;

namespace Platform.Application.Interfaces;

/// <summary>
/// Generates invoices from recorded usage (Phase 3 Step 5.2). Consumes metering records and
/// pricing configuration; does not calculate industry-module-specific charges.
/// </summary>
public interface IBillingService
{
    /// <summary>
    /// Closes a billing period for a tenant, aggregating its recorded usage in
    /// [periodStart, periodEnd) into an invoice priced against the tenant's assigned pricing plan.
    /// </summary>
    Task<Invoice> GenerateInvoiceAsync(
        Guid tenantId,
        DateTime periodStart,
        DateTime periodEnd,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists a tenant's invoices, most recent first. Platform-admin read path - bypasses the
    /// tenant isolation filter the same way <see cref="GenerateInvoiceAsync"/> does, since the
    /// caller (a platform admin) has no tenant context of its own and the tenantId parameter is
    /// the authority here, not ambient context.
    /// </summary>
    Task<IReadOnlyList<Invoice>> GetInvoicesForTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists every invoice across every tenant, most recent first. Platform-admin only.
    /// </summary>
    Task<IReadOnlyList<Invoice>> GetAllInvoicesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves one invoice with its line items, or null if it does not exist.
    /// </summary>
    Task<Invoice?> GetInvoiceByIdAsync(Guid invoiceId, CancellationToken cancellationToken = default);
}
