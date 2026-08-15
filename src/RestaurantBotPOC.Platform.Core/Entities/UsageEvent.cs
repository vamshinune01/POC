using RestaurantBotPOC.Platform.Core.Common;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// An immutable, append-only usage fact recorded for metering (Phase 3 Step 5.1). Never updated
/// or soft-deleted, so this inherits BaseEntity rather than AuditableEntity.
/// </summary>
public class UsageEvent : BaseEntity
{
    /// <summary>
    /// Gets or sets the tenant this usage event was recorded for.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the metric type (see <see cref="Contracts.Common.MetricTypes"/>).
    /// </summary>
    public string MetricType { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the quantity of usage recorded for this event.
    /// </summary>
    public decimal Quantity { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp this usage occurred.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Gets or sets the correlation identifier tying this event back to the request/operation
    /// that produced it.
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional JSON metadata for this event.
    /// </summary>
    public string? Metadata { get; set; }
}
