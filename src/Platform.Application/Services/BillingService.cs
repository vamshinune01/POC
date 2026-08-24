using Platform.Application.Interfaces;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Enums;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Platform.Application.Services;

/// <summary>
/// Implements <see cref="IBillingService"/> by aggregating <see cref="UsageEvent"/> rows into an
/// <see cref="Invoice"/> priced against the tenant's assigned <see cref="PricingPlan"/>.
/// </summary>
public class BillingService : IBillingService
{
    private readonly IPlatformUnitOfWork _unitOfWork;

    public BillingService(IPlatformUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Invoice> GenerateInvoiceAsync(
        Guid tenantId,
        DateTime periodStart,
        DateTime periodEnd,
        CancellationToken cancellationToken = default)
    {
        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId)
            ?? throw new InvalidOperationException($"Tenant {tenantId} was not found.");

        if (tenant.PricingPlanId == null)
        {
            throw new InvalidOperationException($"Tenant {tenantId} has no pricing plan assigned.");
        }

        var plan = await _unitOfWork.PricingPlans.GetByIdAsync(tenant.PricingPlanId.Value)
            ?? throw new InvalidOperationException($"Pricing plan {tenant.PricingPlanId} was not found.");

        var rates = await _unitOfWork.PricingPlanRates.FindAsync(r => r.PricingPlanId == plan.Id);
        var rateByMetricType = rates.ToDictionary(r => r.MetricType, r => r.UnitPrice);

        // IgnoringTenantScope, not FindAsync: this service is invoked by platform-admin callers
        // (no tenant JWT claim, so ITenantContext.TenantId is null) as well as tenant-scoped ones.
        // The fail-closed global filter would otherwise silently return zero usage events - and a
        // zero-usage invoice - whenever the ambient tenant context doesn't happen to match
        // tenantId. The explicit e.TenantId == tenantId check is the actual authority here.
        var usageEvents = await _unitOfWork.UsageEvents.FindIgnoringTenantScopeAsync(
            e => e.TenantId == tenantId && e.Timestamp >= periodStart && e.Timestamp < periodEnd);

        var usageByMetricType = usageEvents
            .GroupBy(e => e.MetricType)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Quantity));

        var billingPeriod = new BillingPeriod
        {
            TenantId = tenantId,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            Status = BillingPeriodStatus.Closed
        };
        await _unitOfWork.BillingPeriods.AddAsync(billingPeriod);

        var invoice = new Invoice
        {
            TenantId = tenantId,
            BillingPeriodId = billingPeriod.Id,
            PricingPlanId = plan.Id,
            InvoiceNumber = $"INV-{tenantId:N}-{periodStart:yyyyMMdd}",
            IssuedDate = DateTime.UtcNow,
            Currency = plan.Currency,
            Status = InvoiceStatus.Draft
        };

        decimal totalAmount = 0m;
        foreach (var (metricType, quantity) in usageByMetricType)
        {
            if (!rateByMetricType.TryGetValue(metricType, out var unitPrice))
            {
                continue; // Plan doesn't price this metric type - not billed.
            }

            var amount = quantity * unitPrice;
            invoice.Lines.Add(new InvoiceLine
            {
                MetricType = metricType,
                Quantity = quantity,
                UnitPrice = unitPrice,
                Amount = amount
            });
            totalAmount += amount;
        }

        invoice.TotalAmount = totalAmount;

        await _unitOfWork.Invoices.AddAsync(invoice);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return invoice;
    }

    public async Task<IReadOnlyList<Invoice>> GetInvoicesForTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var invoices = await _unitOfWork.Invoices.FindIgnoringTenantScopeAsync(i => i.TenantId == tenantId);
        return invoices.OrderByDescending(i => i.IssuedDate).ToList();
    }

    public async Task<IReadOnlyList<Invoice>> GetAllInvoicesAsync(CancellationToken cancellationToken = default)
    {
        var invoices = await _unitOfWork.Invoices.FindIgnoringTenantScopeAsync(i => true);
        return invoices.OrderByDescending(i => i.IssuedDate).ToList();
    }

    public async Task<Invoice?> GetInvoiceByIdAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var invoices = await _unitOfWork.Invoices.FindIgnoringTenantScopeAsync(i => i.Id == invoiceId);
        var invoice = invoices.SingleOrDefault();
        if (invoice == null)
        {
            return null;
        }

        // InvoiceLine carries no TenantId of its own, so it was never subject to the tenant filter
        // in the first place - a plain FindAsync is correct here, not FindIgnoringTenantScopeAsync.
        var lines = await _unitOfWork.InvoiceLines.FindAsync(l => l.InvoiceId == invoiceId);
        invoice.Lines = lines.ToList();

        return invoice;
    }
}
