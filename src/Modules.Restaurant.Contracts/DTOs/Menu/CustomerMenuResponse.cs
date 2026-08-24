namespace Modules.Restaurant.Contracts.DTOs.Menu;

/// <summary>
/// Structured response containing menu categories and menu items for customer browsing.
/// </summary>
public class CustomerMenuResponse
{
    /// <summary>
    /// Gets or sets the list of active menu categories.
    /// </summary>
    public List<MenuCategoryDto> Categories { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of active and available menu items.
    /// </summary>
    public List<MenuItemDto> MenuItems { get; set; } = new();
}
