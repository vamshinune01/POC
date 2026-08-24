namespace Modules.Restaurant.Domain.Enums;

/// <summary>
/// Defines the execution status of a payment transaction.
/// </summary>
public enum PaymentStatus
{
    Pending,
    Completed,
    Failed,
    Refunded
}
