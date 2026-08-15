using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Enums;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// A tenant's billing window - the range of usage an <see cref="Invoice"/> is generated from.
/// </summary>
public class BillingPeriod : AuditableEntity
{
    public Guid TenantId { get; set; }

    public DateTime PeriodStart { get; set; }

    public DateTime PeriodEnd { get; set; }

    public BillingPeriodStatus Status { get; set; } = BillingPeriodStatus.Open;
}
