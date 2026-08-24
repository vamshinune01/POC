using RestaurantBotPOC.Platform.Core.Common;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents a heat level setting for customizable menu items (e.g., None, Mild, Medium, Hot, Extra Hot).
/// </summary>
public class SpiceLevel : BaseEntity
{
    /// <summary>
    /// Gets or sets the name of the spice level (e.g., Medium).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the display order.
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the spice level option is active.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Gets or sets the list of links connecting this spice level to menu items.
    /// </summary>
    public ICollection<MenuItemSpiceLevel> MenuItemSpiceLevels { get; set; } = new List<MenuItemSpiceLevel>();
}
