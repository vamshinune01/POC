namespace RestaurantBotPOC.Contracts.DTOs.Bot;

/// <summary>
/// Detailed info about the restaurant optimized for bot FAQ/profile queries.
/// </summary>
public class BotRestaurantResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? BusinessHours { get; set; }
    public bool IsOpen { get; set; }
    public string? ClosedMessage { get; set; }
}
