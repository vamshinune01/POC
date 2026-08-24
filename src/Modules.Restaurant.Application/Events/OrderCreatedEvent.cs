namespace Modules.Restaurant.Application.Events;

/// <summary>
/// Published after a checkout transaction commits (frozen architecture §21 example:
/// "OrderCreated -> Notification + Metering + Audit + Analytics + Integration Sync").
/// </summary>
public record OrderCreatedEvent(
    Guid OrderId,
    string OrderNumber,
    Guid TenantId,
    Guid RestaurantCustomerId,
    decimal TotalAmount,
    string CorrelationId);
