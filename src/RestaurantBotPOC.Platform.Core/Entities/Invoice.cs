using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Enums;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// An invoice generated from a tenant's <see cref="BillingPeriod"/> usage, priced against the
/// <see cref="PricingPlan"/> the tenant was on at generation time.
/// </summary>
public class Invoice : AuditableEntity
{
    public Guid TenantId { get; set; }

    public Guid BillingPeriodId { get; set; }

    public Guid PricingPlanId { get; set; }

    public string InvoiceNumber { get; set; } = string.Empty;

    public DateTime IssuedDate { get; set; }

    public decimal TotalAmount { get; set; }

    public string Currency { get; set; } = string.Empty;

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
}
