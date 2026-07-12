namespace RestaurantBotPOC.Contracts.DTOs.Bot;

/// <summary>
/// Response payload after initiating a bot ordering session.
/// </summary>
public class BotSessionResponse
{
    /// <summary>
    /// Gets or sets the customer identifier.
    /// </summary>
    public Guid CustomerId { get; set; }

    /// <summary>
    /// Gets or sets the generated session identifier.
    /// </summary>
    public Guid SessionId { get; set; }

    /// <summary>
    /// Gets or sets the restaurant identifier.
    /// </summary>
    public Guid RestaurantId { get; set; }
}
