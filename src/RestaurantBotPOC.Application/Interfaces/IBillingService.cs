using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Application.Interfaces;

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
}
