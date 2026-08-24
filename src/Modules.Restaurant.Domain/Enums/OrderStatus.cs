namespace Modules.Restaurant.Domain.Enums;

/// <summary>
/// Defines the lifecycle states of a customer order.
/// </summary>
public enum OrderStatus
{
    New,
    Accepted,
    Preparing,
    ReadyForPickup,
    Completed,
    Cancelled
}
