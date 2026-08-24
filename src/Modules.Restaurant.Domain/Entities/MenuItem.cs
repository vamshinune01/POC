using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Entities;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents an individual item on the restaurant's menu.
/// </summary>
public class MenuItem : AuditableEntity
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
    /// Gets or sets the associated menu category identifier.
    /// </summary>
    public Guid CategoryId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the menu category.
    /// </summary>
    public MenuCategory Category { get; set; } = null!;

    /// <summary>
    /// Gets or sets the name of the menu item.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a detailed description of the menu item.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets a brief description of the menu item.
    /// </summary>
    public string? ShortDescription { get; set; }

    /// <summary>
    /// Gets or sets the price of the menu item.
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Gets or sets the preparation time in minutes.
    /// </summary>
    public int PreparationTimeMinutes { get; set; }

    /// <summary>
    /// Gets or sets the URL to the image of the menu item.
    /// </summary>
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Gets or sets the calorie count.
    /// </summary>
    public int? Calories { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this item is vegetarian.
    /// </summary>
    public bool IsVegetarian { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this item is vegan.
    /// </summary>
    public bool IsVegan { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this item is gluten-free.
    /// </summary>
    public bool IsGlutenFree { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this item is currently available for order.
    /// </summary>
    public bool IsAvailable { get; set; }

    /// <summary>
    /// Gets or sets the display order.
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Gets or sets the collection of configured spice levels for this item.
    /// </summary>
    public ICollection<MenuItemSpiceLevel> MenuItemSpiceLevels { get; set; } = new List<MenuItemSpiceLevel>();

    /// <summary>
    /// Gets or sets the collection of custom add-ons available for this item.
    /// </summary>
    public ICollection<MenuItemAddOn> MenuItemAddOns { get; set; } = new List<MenuItemAddOn>();
}
