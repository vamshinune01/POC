namespace Modules.Restaurant.Contracts.DTOs.Bot;

/// <summary>
/// Simplified menu item details optimized for AI entity resolution.
/// </summary>
public class BotMenuItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public List<string> AvailableSpiceLevels { get; set; } = new();
    public List<BotAddOnDto> AvailableAddOns { get; set; } = new();
}

/// <summary>
/// Simplified add-on details for bot consumption.
/// </summary>
public class BotAddOnDto
{
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
