namespace RestaurantBotPOC.Contracts.DTOs.Menu;

/// <summary>
/// Data Transfer Object representing a menu item including its spice levels and add-ons.
/// </summary>
public class MenuItemDto
{
    public Guid Id { get; set; }
    public Guid RestaurantId { get; set; }
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ShortDescription { get; set; }
    public decimal Price { get; set; }
    public int PreparationTimeMinutes { get; set; }
    public string? ImageUrl { get; set; }
    public int? Calories { get; set; }
    public bool IsVegetarian { get; set; }
    public bool IsVegan { get; set; }
    public bool IsGlutenFree { get; set; }
    public bool IsAvailable { get; set; }
    public int DisplayOrder { get; set; }
    public List<SpiceLevelDto> SpiceLevels { get; set; } = new();
    public List<AddOnDto> AddOns { get; set; } = new();
}
