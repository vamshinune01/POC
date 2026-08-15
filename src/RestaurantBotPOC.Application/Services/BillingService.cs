using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Enums;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Application.Services;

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

        var usageEvents = await _unitOfWork.UsageEvents.FindAsync(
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
}
