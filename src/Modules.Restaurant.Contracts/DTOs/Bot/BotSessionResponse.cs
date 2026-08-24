namespace Modules.Restaurant.Contracts.DTOs.Bot;

/// <summary>
/// Response payload after initiating a bot ordering session.
/// </summary>
public class BotSessionResponse
{
    /// <summary>
    /// Gets or sets the customer identifier.
    /// </summary>
    public Guid RestaurantCustomerId { get; set; }

    /// <summary>
    /// Gets or sets the generated session identifier.
    /// </summary>
    public Guid SessionId { get; set; }

    /// <summary>
    /// Gets or sets the restaurant identifier.
    /// </summary>
    public Guid TenantId { get; set; }
}
