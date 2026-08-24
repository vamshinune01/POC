namespace Modules.Restaurant.Contracts.DTOs.Order;

/// <summary>
/// Model containing parameters required to transition an order's status.
/// </summary>
public class UpdateOrderStatusRequest
{
    /// <summary>
    /// Gets or sets the target progress status (e.g. Preparing, ReadyForPickup). Required.
    /// </summary>
    public string Status { get; set; } = string.Empty;
}
