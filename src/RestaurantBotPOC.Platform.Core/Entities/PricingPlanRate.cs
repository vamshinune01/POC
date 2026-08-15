using RestaurantBotPOC.Platform.Core.Common;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// The unit price a <see cref="PricingPlan"/> charges for one metric type (see
/// RestaurantBotPOC.Contracts.Common.MetricTypes). Metric types the plan has no rate for are not
/// billed.
/// </summary>
public class PricingPlanRate : AuditableEntity
{
    public Guid PricingPlanId { get; set; }

    public PricingPlan PricingPlan { get; set; } = null!;

    public string MetricType { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }
}
