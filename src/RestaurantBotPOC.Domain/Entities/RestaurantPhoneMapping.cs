using RestaurantBotPOC.Domain.Common;

namespace RestaurantBotPOC.Domain.Entities;

/// <summary>
/// Maps phone numbers dynamically to restaurants for incoming Voice IVR routing.
/// </summary>
public class RestaurantPhoneMapping : AuditableEntity
{
    /// <summary>
    /// Gets or sets the phone number assigned to the restaurant.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the associated restaurant identifier.
    /// </summary>
    public Guid RestaurantId { get; set; }

    /// <summary>
    /// Gets or sets the linked restaurant entity.
    /// </summary>
    public Restaurant? Restaurant { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the mapping is currently active.
    /// </summary>
    public bool IsActive { get; set; } = true;
}
