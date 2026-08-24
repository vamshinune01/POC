using RestaurantBotPOC.Platform.Core.Common;
using Modules.Restaurant.Domain.Enums;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents a payment transaction linked to a customer order.
/// </summary>
public class Payment : BaseEntity
{
    public Payment()
    {
        Id = Guid.Empty; // Overrides BaseEntity Guid.NewGuid() to let EF Core detect it as a new record
        CreatedDate = DateTime.UtcNow;
        PaymentDate = DateTime.UtcNow;
    }

    /// <summary>
    /// Gets or sets the associated order identifier.
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the order.
    /// </summary>
    public Order Order { get; set; } = null!;

    /// <summary>
    /// Gets or sets the unique external transaction logging identifier.
    /// </summary>
    public string TransactionId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the method of payment.
    /// </summary>
    public PaymentMethod PaymentMethod { get; set; }

    /// <summary>
    /// Gets or sets the cash volume processed.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Gets or sets the final transaction outcome status.
    /// </summary>
    public PaymentStatus PaymentStatus { get; set; }

    /// <summary>
    /// Gets or sets the timestamp when the payment transaction completed.
    /// </summary>
    public DateTime PaymentDate { get; set; }

    /// <summary>
    /// Gets or sets the date and time when this record was generated.
    /// </summary>
    public DateTime CreatedDate { get; set; }
}
