namespace Modules.Restaurant.Contracts.DTOs.Bot;

/// <summary>
/// Simplified menu payload response optimized for AI platforms.
/// </summary>
public class BotMenuResponse
{
    public string RestaurantName { get; set; } = string.Empty;
    public List<BotCategoryDto> Categories { get; set; } = new();
}

/// <summary>
/// Simplified category details containing lists of simplified items.
/// </summary>
public class BotCategoryDto
{
    public string Name { get; set; } = string.Empty;
    public List<BotMenuItemDto> Items { get; set; } = new();
}
