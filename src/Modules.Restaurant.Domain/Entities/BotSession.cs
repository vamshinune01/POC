using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Entities;
using Modules.Restaurant.Domain.Enums;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents an active or inactive AI bot ordering session.
/// </summary>
public class BotSession : AuditableEntity
{
    /// <summary>
    /// Gets or sets the associated tenant identifier.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the tenant.
    /// </summary>
    public Tenant Tenant { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated customer identifier. Nullable if customer is not yet identified.
    /// </summary>
    public Guid? RestaurantCustomerId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the customer.
    /// </summary>
    public RestaurantCustomer? RestaurantCustomer { get; set; }

    /// <summary>
    /// Gets or sets the unique session identifier generated/tracked by the bot integration platform.
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the bot communication channel (e.g. Chat, Voice, WhatsApp).
    /// </summary>
    public Channel Channel { get; set; }

    /// <summary>
    /// Gets or sets the date and time of the last user activity in this session.
    /// </summary>
    public DateTime LastActivityDate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this bot session is active.
    /// </summary>
    public bool IsActive { get; set; } = true;
}
