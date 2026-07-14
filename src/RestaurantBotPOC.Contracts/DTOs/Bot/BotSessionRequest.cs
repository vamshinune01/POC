namespace RestaurantBotPOC.Contracts.DTOs.Bot;

/// <summary>
/// Payload to start a new AI bot ordering session.
/// </summary>
public class BotSessionRequest
{
    /// <summary>
    /// Gets or sets the associated restaurant identifier.
    /// </summary>
    public Guid? RestaurantId { get; set; }

    /// <summary>
    /// Gets or sets the phone number dialed by the customer (DNIS).
    /// </summary>
    public string? DialedPhoneNumber { get; set; }

    /// <summary>
    /// Gets or sets the customer's phone number.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the channel used (e.g. Chat, Voice, WhatsApp).
    /// </summary>
    public string Channel { get; set; } = string.Empty;
}
