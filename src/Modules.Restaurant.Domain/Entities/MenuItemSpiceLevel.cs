using RestaurantBotPOC.Platform.Core.Common;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Join table mapping menu items to their available spice level options.
/// </summary>
public class MenuItemSpiceLevel : BaseEntity
{
    public MenuItemSpiceLevel()
    {
        Id = Guid.Empty; // Overrides BaseEntity Guid.NewGuid() to let EF Core detect it as a new record
    }

    /// <summary>
    /// Gets or sets the menu item identifier.
    /// </summary>
    public Guid MenuItemId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the associated menu item.
    /// </summary>
    public MenuItem MenuItem { get; set; } = null!;

    /// <summary>
    /// Gets or sets the spice level identifier.
    /// </summary>
    public Guid SpiceLevelId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the associated spice level.
    /// </summary>
    public SpiceLevel SpiceLevel { get; set; } = null!;
}
