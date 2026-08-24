using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Entities;
using Modules.Restaurant.Domain.Enums;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents a customer order in the restaurant system.
/// </summary>
public class Order : AuditableEntity
{
    public Order()
    {
        Id = Guid.Empty; // Overrides BaseEntity Guid.NewGuid() to let EF Core detect it as a new record
    }

    /// <summary>
    /// Gets or sets the unique order tracking number.
    /// </summary>
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the associated tenant identifier.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the tenant.
    /// </summary>
    public Tenant Tenant { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated restaurant customer identifier.
    /// </summary>
    public Guid RestaurantCustomerId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the customer.
    /// </summary>
    public RestaurantCustomer RestaurantCustomer { get; set; } = null!;

    /// <summary>
    /// Gets or sets the order subtotal (item base pricing).
    /// </summary>
    public decimal Subtotal { get; set; }

    /// <summary>
    /// Gets or sets the tax amount calculated on the order subtotal + add-ons.
    /// </summary>
    public decimal TaxAmount { get; set; }

    /// <summary>
    /// Gets or sets the total transaction amount (Subtotal + Add-ons + Tax).
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Gets or sets the progress status of the order.
    /// </summary>
    public OrderStatus OrderStatus { get; set; }

    /// <summary>
    /// Gets or sets the checkout payment execution status.
    /// </summary>
    public PaymentStatus PaymentStatus { get; set; }

    /// <summary>
    /// Gets or sets the method used to finalize payment.
    /// </summary>
    public PaymentMethod PaymentMethod { get; set; }

    /// <summary>
    /// Gets or sets the requested pickup date and time. Optional.
    /// </summary>
    public DateTime? PickupTime { get; set; }

    /// <summary>
    /// Gets or sets special notes provided by the customer. Optional.
    /// </summary>
    public string? CustomerNotes { get; set; }

    /// <summary>
    /// Gets or sets the collection of menu items included in this order.
    /// </summary>
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    /// <summary>
    /// Gets or sets the payment transaction associated with this order.
    /// </summary>
    public Payment? Payment { get; set; }
}
